using Deface.NET.Common;
using Deface.NET.Configuration.Provider.Interfaces;
using Deface.NET.Graphics.Models;
using Microsoft.ML.OnnxRuntime;
using SkiaSharp;

namespace Deface.NET.ObjectDetection.ONNX;

internal class OnnxDetector : OnnxDetectorBase, IOnnxDetector
{
    private static readonly string[] InputNames = [OnnxDetectorConstants.Input];
    private static readonly string[] OutputNames = [OnnxDetectorConstants.Boxes, OnnxDetectorConstants.Scores];
    private static readonly SKSamplingOptions FastSampling = new(SKFilterMode.Nearest, SKMipmapMode.None);
    private static readonly float[] ByteToFloatLut = CreateByteToFloatLut();

    private readonly InferenceSession _session;
    private readonly RunOptions _runOptions = new();
    private readonly object _inferenceLock = new();

    private readonly float[] _imageBuffer = new float[1 * 3 * OnnxDetectorConstants.Height * OnnxDetectorConstants.Width];
    private readonly float[] _boxesBuffer = new float[1 * OnnxDetectorConstants.NumAnchors * OnnxDetectorConstants.BoxStride];
    private readonly float[] _scoresBuffer = new float[1 * OnnxDetectorConstants.NumAnchors * OnnxDetectorConstants.NumClasses];

    private readonly OrtValue _inputOrtValue;
    private readonly OrtValue _boxesOrtValue;
    private readonly OrtValue _scoresOrtValue;
    private readonly OrtValue[] _inputValues;
    private readonly OrtValue[] _outputValues;

    private readonly SKBitmap _resizedBitmap;
    private int _lastInputWidth = -1;
    private int _lastInputHeight = -1;

    private const float IouThreshold = 0.45f;

    public OnnxDetector(IOnnxProvider onnxProvider, ISettingsProvider settingsProvider, IAppFiles appFiles)
        : base(onnxProvider, settingsProvider.Settings, appFiles.ModelONNX)
    {
        _session = GetInferenceSession();
        _resizedBitmap = new(OnnxDetectorConstants.Width, OnnxDetectorConstants.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);

        _inputOrtValue = OrtValue.CreateTensorValueFromMemory(
            _imageBuffer,
            [1, 3, OnnxDetectorConstants.Height, OnnxDetectorConstants.Width]);
        _boxesOrtValue = OrtValue.CreateTensorValueFromMemory(
            _boxesBuffer,
            [1, OnnxDetectorConstants.NumAnchors, OnnxDetectorConstants.BoxStride]);
        _scoresOrtValue = OrtValue.CreateTensorValueFromMemory(
            _scoresBuffer,
            [1, OnnxDetectorConstants.NumAnchors, OnnxDetectorConstants.NumClasses]);

        _inputValues = [_inputOrtValue];
        _outputValues = [_boxesOrtValue, _scoresOrtValue];
    }

    public List<DetectedObject> Detect(Frame frame, Settings settings)
    {
        if (settings.DisableFaceDetection && settings.DisableLicensePlateDetection)
        {
            return [];
        }

        lock (_inferenceLock)
        {
            PreprocessImage(frame);

            _session.Run(_runOptions, InputNames, _inputValues, OutputNames, _outputValues);

            return PostProcess(_boxesBuffer, _scoresBuffer, frame.Width, frame.Height, settings);
        }
    }

    public void Dispose()
    {
        _inputOrtValue.Dispose();
        _boxesOrtValue.Dispose();
        _scoresOrtValue.Dispose();
        _runOptions.Dispose();
        _resizedBitmap.Dispose();
        _session.Dispose();
    }

    private void PreprocessImage(Frame frame)
    {
        const int targetWidth = OnnxDetectorConstants.Width;
        const int targetHeight = OnnxDetectorConstants.Height;

        var scale = Math.Min((float)targetWidth / frame.Width, (float)targetHeight / frame.Height);
        var scaledWidth = (int)(frame.Width * scale);
        var scaledHeight = (int)(frame.Height * scale);
        var offsetX = (targetWidth - scaledWidth) / 2;
        var offsetY = (targetHeight - scaledHeight) / 2;

        if (frame.Width != _lastInputWidth || frame.Height != _lastInputHeight)
        {
            _resizedBitmap.Erase(SKColors.Black);
            Array.Clear(_imageBuffer);
            _lastInputWidth = frame.Width;
            _lastInputHeight = frame.Height;
        }

        var sourceBitmap = (SKBitmap)frame;
        bool directCopy = frame.Width == scaledWidth && frame.Height == scaledHeight;

        if (!directCopy)
        {
            using var srcPixmap = sourceBitmap.PeekPixels();
            using var dstPixmap = _resizedBitmap.PeekPixels();
            var subsetRect = new SKRectI(offsetX, offsetY, offsetX + scaledWidth, offsetY + scaledHeight);
            using var subDstPixmap = dstPixmap.ExtractSubset(subsetRect);

            if (subDstPixmap is not null)
            {
                srcPixmap.ScalePixels(subDstPixmap, FastSampling);
            }
            else
            {
                using SKCanvas canvas = new(_resizedBitmap);
                canvas.DrawBitmap(sourceBitmap, new SKRect(offsetX, offsetY, offsetX + scaledWidth, offsetY + scaledHeight), FastSampling);
            }
        }

        unsafe
        {
            var pixelsBase = (byte*)(directCopy ? sourceBitmap.GetPixels() : _resizedBitmap.GetPixels());
            int srcRowBytes = directCopy ? sourceBitmap.RowBytes : _resizedBitmap.RowBytes;
            const int total = targetWidth * targetHeight;
            const int offsetG = total;
            const int offsetB = 2 * total;

            fixed (float* dstBase = _imageBuffer)
            fixed (float* lut = ByteToFloatLut)
            {
                float* dstRBase = dstBase;
                float* dstGBase = dstBase + offsetG;
                float* dstBBase = dstBase + offsetB;

                int endY = offsetY + scaledHeight;
                int endX = offsetX + scaledWidth;

                for (int y = offsetY; y < endY; y++)
                {
                    int rowPixelOffset = y * targetWidth;
                    byte* p = directCopy
                        ? pixelsBase + (y - offsetY) * srcRowBytes
                        : pixelsBase + y * srcRowBytes + offsetX * 4;
                    float* dstR = dstRBase + rowPixelOffset;
                    float* dstG = dstGBase + rowPixelOffset;
                    float* dstB = dstBBase + rowPixelOffset;

                    for (int x = offsetX; x < endX; x++)
                    {
                        dstR[x] = lut[p[2]];
                        dstG[x] = lut[p[1]];
                        dstB[x] = lut[p[0]];
                        p += 4;
                    }
                }
            }
        }
    }

    private static float[] CreateByteToFloatLut()
    {
        var lut = new float[256];
        const float scale = 1f / 255f;
        for (int i = 0; i < 256; i++)
        {
            lut[i] = i * scale;
        }
        return lut;
    }

    internal static List<DetectedObject> PostProcess(
        ReadOnlySpan<float> boxes,
        ReadOnlySpan<float> scores,
        int originalW,
        int originalH,
        Settings settings)
    {
        var detectFaces = !settings.DisableFaceDetection;
        var detectPlates = !settings.DisableLicensePlateDetection;

        if (detectFaces && detectPlates)
        {
            var faceDetections = new List<DetectedObject>();
            var plateDetections = new List<DetectedObject>();
            var faceThreshold = settings.FaceThreshold;
            var plateThreshold = settings.LicensePlateThreshold;

            for (int i = 0; i < OnnxDetectorConstants.NumAnchors; i++)
            {
                int s = i * OnnxDetectorConstants.NumClasses;
                float faceScore = scores[s + OnnxDetectorConstants.FaceClassId];
                float plateScore = scores[s + OnnxDetectorConstants.LicensePlateClassId];

                if (faceScore >= faceThreshold)
                {
                    int b = i * OnnxDetectorConstants.BoxStride;
                    faceDetections.Add(new DetectedObject(boxes[b], boxes[b + 1], boxes[b + 2], boxes[b + 3], faceScore));
                }

                if (plateScore >= plateThreshold)
                {
                    int b = i * OnnxDetectorConstants.BoxStride;
                    plateDetections.Add(new DetectedObject(boxes[b], boxes[b + 1], boxes[b + 2], boxes[b + 3], plateScore));
                }
            }

            var results = new List<DetectedObject>();
            if (faceDetections.Count > 0)
            {
                var nmsFaces = PostProcessingHelper.NMS(faceDetections, IouThreshold);
                results.AddRange(PostProcessingHelper.RescaleBoundingBoxes(
                    nmsFaces, originalW, originalH, OnnxDetectorConstants.Width, OnnxDetectorConstants.Height));
            }

            if (plateDetections.Count > 0)
            {
                var nmsPlates = PostProcessingHelper.NMS(plateDetections, IouThreshold);
                results.AddRange(PostProcessingHelper.RescaleBoundingBoxes(
                    nmsPlates, originalW, originalH, OnnxDetectorConstants.Width, OnnxDetectorConstants.Height));
            }

            return results;
        }

        if (detectFaces)
        {
            return ExtractClass(
                boxes,
                scores,
                OnnxDetectorConstants.FaceClassId,
                settings.FaceThreshold,
                originalW,
                originalH);
        }

        if (detectPlates)
        {
            return ExtractClass(
                boxes,
                scores,
                OnnxDetectorConstants.LicensePlateClassId,
                settings.LicensePlateThreshold,
                originalW,
                originalH);
        }

        return [];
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

        for (int i = 0; i < OnnxDetectorConstants.NumAnchors; i++)
        {
            float score = scores[i * OnnxDetectorConstants.NumClasses + classId];
            if (score < confThreshold)
            {
                continue;
            }

            int b = i * OnnxDetectorConstants.BoxStride;
            detections.Add(new DetectedObject(boxes[b], boxes[b + 1], boxes[b + 2], boxes[b + 3], score));
        }

        if (detections.Count == 0)
        {
            return detections;
        }

        var nms = PostProcessingHelper.NMS(detections, IouThreshold);
        return PostProcessingHelper.RescaleBoundingBoxes(
            nms,
            originalW,
            originalH,
            OnnxDetectorConstants.Width,
            OnnxDetectorConstants.Height);
    }
}
