using Deface.NET.Common;
using Deface.NET.Configuration.Provider.Interfaces;
using Deface.NET.Graphics.Models;
using Deface.NET.ObjectDetection.ONNX;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SkiaSharp;

namespace Deface.NET.ObjectDetection.UnifiedTwoClass;

internal class UnifiedTwoClassDetector : OnnxDetectorBase<Input, Output>, IUnifiedTwoClassDetector
{
    private readonly InferenceSession _session;
    private readonly Tensor<float> _inputTensor;
    private readonly IReadOnlyCollection<NamedOnnxValue> _inputs;
    private readonly object _inferenceLock = new();
    private readonly float[] _imageBuffer = new float[1 * 3 * UnifiedTwoClassConstants.Height * UnifiedTwoClassConstants.Width];

    private const float IouThreshold = 0.45f;

    public UnifiedTwoClassDetector(IOnnxProvider onnxProvider, ISettingsProvider settingsProvider, IAppFiles appFiles)
        : base(onnxProvider, settingsProvider.Settings, appFiles.DefaceTwoClassONNX)
    {
        _session = GetInferenceSession();
        _inputTensor = new DenseTensor<float>(_imageBuffer, [1, 3, UnifiedTwoClassConstants.Height, UnifiedTwoClassConstants.Width]);
        _inputs = [NamedOnnxValue.CreateFromTensor(UnifiedTwoClassConstants.Input, _inputTensor)];
    }

    public List<DetectedObject> Detect(Frame frame, Settings settings)
    {
        if (settings.DisableFaceDetection && settings.DisableLicensePlateDetection)
        {
            return [];
        }

        lock (_inferenceLock)
        {
            PreprocessImage(frame, _imageBuffer);

            using var outputs = _session.Run(_inputs);
            var boxes = GetOutputTensorBuffer(outputs, UnifiedTwoClassConstants.Boxes);
            var scores = GetOutputTensorBuffer(outputs, UnifiedTwoClassConstants.Scores);

            return PostProcess(boxes, scores, frame.Width, frame.Height, settings);
        }
    }

    public void Dispose() => _session.Dispose();

    private static void PreprocessImage(Frame frame, float[] imageData)
    {
        using var resizedFrame = frame.AsRescaledWithPadding(UnifiedTwoClassConstants.Width, UnifiedTwoClassConstants.Height);
        var resized = (SKBitmap)resizedFrame;

        unsafe
        {
            var pixels = (byte*)resized.GetPixels();
            int total = UnifiedTwoClassConstants.Width * UnifiedTwoClassConstants.Height;
            int offsetG = total;
            int offsetB = 2 * total;
            const float scale = 1f / 255f;

            for (int i = 0; i < total; i++)
            {
                byte* p = pixels + i * 4; // BGRA memory
                imageData[i] = p[2] * scale;           // R
                imageData[offsetG + i] = p[1] * scale; // G
                imageData[offsetB + i] = p[0] * scale; // B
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

    internal static List<DetectedObject> PostProcess(
        ReadOnlySpan<float> boxes,
        ReadOnlySpan<float> scores,
        int originalW,
        int originalH,
        Settings settings)
    {
        var results = new List<DetectedObject>();

        if (!settings.DisableFaceDetection)
        {
            results.AddRange(ExtractClass(
                boxes,
                scores,
                UnifiedTwoClassConstants.FaceClassId,
                settings.FaceThreshold,
                originalW,
                originalH));
        }

        if (!settings.DisableLicensePlateDetection)
        {
            results.AddRange(ExtractClass(
                boxes,
                scores,
                UnifiedTwoClassConstants.LicensePlateClassId,
                settings.LicensePlateThreshold,
                originalW,
                originalH));
        }

        return results;
    }

    private static List<DetectedObject> ExtractClass(
        ReadOnlySpan<float> boxes,
        ReadOnlySpan<float> scores,
        int classId,
        float confThreshold,
        int originalW,
        int originalH)
    {
        var detections = new List<DetectedObject>();

        for (int i = 0; i < UnifiedTwoClassConstants.NumAnchors; i++)
        {
            float score = scores[i * UnifiedTwoClassConstants.NumClasses + classId];
            if (score < confThreshold)
            {
                continue;
            }

            int b = i * UnifiedTwoClassConstants.BoxStride;
            float x1 = boxes[b + 0];
            float y1 = boxes[b + 1];
            float x2 = boxes[b + 2];
            float y2 = boxes[b + 3];

            detections.Add(new DetectedObject(x1, y1, x2, y2, score));
        }

        var nms = PostProcessingHelper.NMS(detections, IouThreshold);
        return PostProcessingHelper.RescaleBoundingBoxes(
            nms,
            originalW,
            originalH,
            UnifiedTwoClassConstants.Width,
            UnifiedTwoClassConstants.Height);
    }
}
