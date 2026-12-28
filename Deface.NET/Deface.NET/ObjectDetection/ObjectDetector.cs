using Deface.NET.Graphics.Models;
using Deface.NET.ObjectDetection.ONNX;

namespace Deface.NET.ObjectDetection;

/// <summary>
/// Orchestrates 2-class object detection (faces + license plates) in a single ONNX inference pass.
/// </summary>
internal class ObjectDetector(IOnnxDetector onnxDetector) : IObjectDetector
{
    private readonly IOnnxDetector _onnxDetector = onnxDetector;

    public List<DetectedObject> Detect(Frame frame, Settings settings)
    {
        var objects = _onnxDetector.Detect(frame, settings);
        return objects.Select(x => x.GetResized(settings.MaskScale)).ToList();
    }
}
