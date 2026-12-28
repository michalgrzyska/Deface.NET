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
        if (objects.Count == 0 || settings.MaskScale == 1.0f)
        {
            return objects;
        }

        var resized = new List<DetectedObject>(objects.Count);
        for (int i = 0; i < objects.Count; i++)
        {
            resized.Add(objects[i].GetResized(settings.MaskScale));
        }

        return resized;
    }
}
