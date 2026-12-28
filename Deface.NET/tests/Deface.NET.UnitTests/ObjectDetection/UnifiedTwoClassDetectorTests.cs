using Deface.NET.ObjectDetection.UnifiedTwoClass;
using Deface.NET.UnitTests._TestsConfig;

namespace Deface.NET.UnitTests.ObjectDetection;

[Collection(nameof(SettingsCollection))]
public class UnifiedTwoClassDetectorTests(SettingsFixture settingsFixture)
{
    private readonly SettingsFixture _settingsFixture = settingsFixture;

    private static (float[] Boxes, float[] Scores) CreateBuffers()
    {
        var boxes = new float[UnifiedTwoClassConstants.NumAnchors * UnifiedTwoClassConstants.BoxStride];
        var scores = new float[UnifiedTwoClassConstants.NumAnchors * UnifiedTwoClassConstants.NumClasses];

        // Anchor 0: face with high score
        boxes[0] = 100; boxes[1] = 100; boxes[2] = 200; boxes[3] = 200;
        scores[0] = 0.9f; // face
        scores[1] = 0.1f; // license_plate

        // Anchor 1: license plate with high score
        boxes[4] = 300; boxes[5] = 300; boxes[6] = 420; boxes[7] = 350;
        scores[2] = 0.05f; // face
        scores[3] = 0.85f; // license_plate

        return (boxes, scores);
    }

    [Fact]
    public void PostProcess_BothEnabled_ReturnsBothClasses()
    {
        var (boxes, scores) = CreateBuffers();
        var settings = _settingsFixture.WithAction(s =>
        {
            s.FaceThreshold = 0.5f;
            s.LicensePlateThreshold = 0.5f;
            s.DisableFaceDetection = false;
            s.DisableLicensePlateDetection = false;
        });

        var result = UnifiedTwoClassDetector.PostProcess(boxes, scores, 640, 640, settings);

        result.Count.ShouldBe(2);
    }

    [Fact]
    public void PostProcess_FaceDisabled_ReturnsOnlyLicensePlate()
    {
        var (boxes, scores) = CreateBuffers();
        var settings = _settingsFixture.WithAction(s =>
        {
            s.FaceThreshold = 0.5f;
            s.LicensePlateThreshold = 0.5f;
            s.DisableFaceDetection = true;
            s.DisableLicensePlateDetection = false;
        });

        var result = UnifiedTwoClassDetector.PostProcess(boxes, scores, 640, 640, settings);

        result.Count.ShouldBe(1);
        result[0].X1.ShouldBe(300);
        result[0].Y1.ShouldBe(300);
    }

    [Fact]
    public void PostProcess_LicensePlateDisabled_ReturnsOnlyFace()
    {
        var (boxes, scores) = CreateBuffers();
        var settings = _settingsFixture.WithAction(s =>
        {
            s.FaceThreshold = 0.5f;
            s.LicensePlateThreshold = 0.5f;
            s.DisableFaceDetection = false;
            s.DisableLicensePlateDetection = true;
        });

        var result = UnifiedTwoClassDetector.PostProcess(boxes, scores, 640, 640, settings);

        result.Count.ShouldBe(1);
        result[0].X1.ShouldBe(100);
        result[0].Y1.ShouldBe(100);
    }
}
