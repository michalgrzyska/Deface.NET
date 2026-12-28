using Deface.NET.Graphics.Models;
using Deface.NET.ObjectDetection;
using Deface.NET.ObjectDetection.UnifiedTwoClass;
using Deface.NET.UnitTests._TestsConfig;
using Deface.NET.UnitTests.Graphics.Helpers;
using NSubstitute;

namespace Deface.NET.UnitTests.ObjectDetection;

[Collection(nameof(SettingsCollection))]
public class ObjectDetectorTests
{
    private readonly SettingsFixture _settingsFixture;
    private readonly IUnifiedTwoClassDetector _unifiedDetector;
    private readonly ObjectDetector _objectDetector;

    private readonly List<DetectedObject> testData =
    [
        new(1, 1, 2, 2, 1),
        new(1, 1, 2, 2, 1),
    ];

    public ObjectDetectorTests(SettingsFixture settingsFixture)
    {
        _settingsFixture = settingsFixture;
        _unifiedDetector = Substitute.For<IUnifiedTwoClassDetector>();
        _objectDetector = new(_unifiedDetector);

        _unifiedDetector
            .Detect(Arg.Any<Frame>(), Arg.Any<Settings>())
            .Returns(testData);
    }

    [Fact]
    public void Detect_UnifiedDetectorCalledOnceAndObjectsAreResized()
    {
        var settings = _settingsFixture.Settings;
        var frame = TestFrameHelper.GetTestFrame();

        var objects = _objectDetector.Detect(frame, settings);

        _unifiedDetector.Received(1).Detect(frame, settings);
        objects.Count.ShouldBe(testData.Count);
        objects.ShouldAllBe(x => x.IsResized);
    }
}
