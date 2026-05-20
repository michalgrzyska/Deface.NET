using Deface.NET.Common;
using Deface.NET.Configuration.Provider.Interfaces;
using Deface.NET.Graphics.Models;
using Deface.NET.ObjectDetection.ONNX;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SkiaSharp;
using System.Buffers;

namespace Deface.NET.ObjectDetection.UltraFace;

internal class UltraFaceDetector : OnnxDetectorBase<Input, Output>, IUltraFaceDetector
{
    private readonly InferenceSession _session;
    private readonly Tensor<float> _inputTensor;
    private readonly IReadOnlyCollection<NamedOnnxValue> _inputs;
    private readonly object _inferenceLock = new();
    private readonly float[] _imageBuffer = new float[1 * 3 * Height * Width];

    private const int Width = 640;
    private const int Height = 480;
    private const float IouThreshold = 0.5f;

    // GpuDeviceId goes from global settings
    public UltraFaceDetector(IOnnxProvider onnxProvider, ISettingsProvider settingsProvider, IAppFiles appFiles)
        : base(onnxProvider, settingsProvider.Settings, appFiles.UltraFaceONNX)
    {
        _session = GetInferenceSession();
        _inputTensor = new DenseTensor<float>(_imageBuffer, [1, 3, Height, Width]);
        _inputs = [NamedOnnxValue.CreateFromTensor(UltraFaceConstants.Input, _inputTensor)];
    }

    public List<DetectedObject> Detect(Frame frame, Settings settings)
    {
        lock (_inferenceLock)
        {
            PreprocessImage(frame, _imageBuffer);

            using var outputs = _session.Run(_inputs);
            var scores = GetOutputTensorBuffer(outputs, UltraFaceConstants.Scores);
            var boxes = GetOutputTensorBuffer(outputs, UltraFaceConstants.Boxes);
            var result = PostProcess(scores, boxes, frame.Width, frame.Height, settings.FaceThreshold);

            return result;
        }
    }

    public void Dispose()
    {
        _session.Dispose();
    }

    private static void PreprocessImage(Frame frame, float[] imageData)
    {
        using var resizedFrame = frame.AsRescaledWithPadding(Width, Height);
        var resized = (SKBitmap)resizedFrame;

        unsafe
        {
            var pixels = (byte*)resized.GetPixels();

            var totalPixels = Height * Width;
            var offsetG = totalPixels;
            var offsetB = 2 * totalPixels;
            const float normalizationScale = 1f / 128f;

            var indexR = 0;
            var indexG = offsetG;
            var indexB = offsetB;
            var pixel = pixels;

            for (int i = 0; i < totalPixels; i++)
            {
                imageData[indexR++] = (pixel[0] - 127f) * normalizationScale;
                imageData[indexG++] = (pixel[1] - 127f) * normalizationScale;
                imageData[indexB++] = (pixel[2] - 127f) * normalizationScale;
                pixel += 4;
            }
        }
    }

    private static ReadOnlySpan<float> GetOutputTensorBuffer(IDisposableReadOnlyCollection<DisposableNamedOnnxValue> outputs, string name)
    {
        var tensor = outputs.First(x => x.Name == name).AsTensor<float>();

        if (tensor is DenseTensor<float> denseTensor)
        {
            return denseTensor.Buffer.Span;
        }

        return tensor.ToArray();
    }

    private static List<DetectedObject> PostProcess(ReadOnlySpan<float> scores, ReadOnlySpan<float> boxes, int originalW, int originalH, float confidenceThreshold)
    {
        List<DetectedObject> faces = [];
        var numBoxes = scores.Length / 2;

        for (int i = 0; i < numBoxes; i++)
        {
            var score = scores[i * 2 + 1];

            if (score > confidenceThreshold)
            {
                var x1 = boxes[i * 4] * Width;
                var y1 = boxes[i * 4 + 1] * Height;
                var x2 = boxes[i * 4 + 2] * Width;
                var y2 = boxes[i * 4 + 3] * Height;

                faces.Add(new((int)x1, (int)y1, (int)x2, (int)y2, score));
            }
        }

        var boxesNms = PostProcessingHelper.NMS(faces, IouThreshold);
        var rescaledBoxes = PostProcessingHelper.RescaleBoundingBoxes(boxesNms, originalW, originalH, Width, Height);

        return rescaledBoxes;
    }
}