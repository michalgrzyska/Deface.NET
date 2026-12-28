using Deface.NET.Graphics.Models;
using Deface.NET.ObjectDetection.UnifiedTwoClass;

namespace Deface.NET.ObjectDetection;

/// <summary>
/// Orchestrates unified 2-class object detection (faces + license plates) in a single inference pass.
/// </summary>
internal class ObjectDetector(IUnifiedTwoClassDetector unifiedDetector) : IObjectDetector
{
    private readonly IUnifiedTwoClassDetector _unifiedDetector = unifiedDetector;

    public List<DetectedObject> Detect(Frame frame, Settings settings)
    {
        var objects = _unifiedDetector.Detect(frame, settings);
        return objects.Select(x => x.GetResized(settings.MaskScale)).ToList();
    }
}
