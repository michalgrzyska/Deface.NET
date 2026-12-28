using Deface.NET.Common;
using Deface.NET.Configuration.Provider.Interfaces;
using Deface.NET.ObjectDetection.ONNX;
using Deface.NET.System;
using Deface.NET.UnitTests._TestsConfig;
using Deface.NET.UnitTests.Graphics.Helpers;
using NSubstitute;

namespace Deface.NET.UnitTests.ObjectDetection;

[Collection(nameof(SettingsCollection))]
public class OnnxDetectorTests : IDisposable
{
    private readonly OnnxDetector _detector;
    private readonly SettingsFixture _settingsFixture;

    public OnnxDetectorTests(SettingsFixture settingsFixture)
    {
        _settingsFixture = settingsFixture;

        var settingsProvider = Substitute.For<ISettingsProvider>();
        settingsProvider.Settings.Returns(_settingsFixture.Settings);

        var fileSystem = Substitute.For<IFileSystem>();
        fileSystem.BaseDirectory.Returns(AppContext.BaseDirectory);
        fileSystem.Exists(Arg.Any<string>()).Returns(true);

        AppFiles appFiles = new(fileSystem);

        _detector = new(GetOnnxProvider(), settingsProvider, appFiles);
    }

    [Theory]
    [InlineData(TestResources.TestResources.Photo1, 1)]
    [InlineData(TestResources.TestResources.Photo2, 1)]
    [InlineData(TestResources.TestResources.Photo4, 7)]
    [InlineData(TestResources.TestResources.Photo6, 0)]
    public void Detect_ProperData_DetectsProperAmountOfFaces(string imagePath, int expectedFaces)
    {
        var settings = _settingsFixture.WithAction(x =>
        {
            x.FaceThreshold = 0.8f;
            x.DisableFaceDetection = false;
            x.DisableLicensePlateDetection = true;
        });

        var frame = TestFrameHelper.GetTestFrame(imagePath);

        var result = _detector.Detect(frame, settings);

        result.Count.ShouldBe(expectedFaces);
    }

    [Theory]
    [InlineData(TestResources.TestResources.Car1, 1)]
    [InlineData(TestResources.TestResources.Car2, 1)]
    public void Detect_ProperData_DetectsProperAmountOfPlates(string imagePath, int expectedPlates)
    {
        var settings = _settingsFixture.WithAction(x =>
        {
            x.LicensePlateThreshold = 0.8f;
            x.DisableFaceDetection = true;
            x.DisableLicensePlateDetection = false;
        });

        var frame = TestFrameHelper.GetTestFrame(imagePath);

        var result = _detector.Detect(frame, settings);

        result.Count.ShouldBe(expectedPlates);
    }

    [Fact]
    public void Detect_SequentialDifferentImageDimensions_DetectsProperly()
    {
        var settings = _settingsFixture.WithAction(x =>
        {
            x.FaceThreshold = 0.8f;
            x.DisableFaceDetection = false;
            x.DisableLicensePlateDetection = true;
        });

        using var frame1 = TestFrameHelper.GetTestFrame(TestResources.TestResources.Photo1);
        using var frame2 = TestFrameHelper.GetTestFrame(TestResources.TestResources.Photo4);

        var result1 = _detector.Detect(frame1, settings);
        var result2 = _detector.Detect(frame2, settings);

        result1.Count.ShouldBe(1);
        result2.Count.ShouldBe(7);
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

        var result = OnnxDetector.PostProcess(boxes, scores, 640, 640, settings);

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

        var result = OnnxDetector.PostProcess(boxes, scores, 640, 640, settings);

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

        var result = OnnxDetector.PostProcess(boxes, scores, 640, 640, settings);

        result.Count.ShouldBe(1);
        result[0].X1.ShouldBe(100);
        result[0].Y1.ShouldBe(100);
    }

    public void Dispose() => _detector.Dispose();

    private static (float[] Boxes, float[] Scores) CreateBuffers()
    {
        var boxes = new float[OnnxDetectorConstants.NumAnchors * OnnxDetectorConstants.BoxStride];
        var scores = new float[OnnxDetectorConstants.NumAnchors * OnnxDetectorConstants.NumClasses];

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

    private static IOnnxProvider GetOnnxProvider()
    {
        var provider = Substitute.For<IOnnxProvider>();

        provider.IsCpuAvailable().Returns(true);
        provider.IsGpuAvailable().Returns(true);

        return provider;
    }
}
