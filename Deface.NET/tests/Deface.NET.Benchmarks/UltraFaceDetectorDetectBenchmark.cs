using BenchmarkDotNet.Attributes;
using Microsoft.VSDiagnostics;

namespace Deface.NET.Benchmarks;
[CPUUsageDiagnoser]
public class UltraFaceDetectorDetectBenchmark
{
    private IDefaceService _defaceService = null!;
    private string _outputPath = null!;

    [GlobalSetup]
    public void Setup()
    {
        _defaceService = DefaceProvider.GetDefaceService(settings =>
        {
            settings.FaceThreshold = 0.8f;
            settings.DisableLicensePlateDetection = true;
            settings.AnonimizationMethod = AnonimizationMethod.Color(255, 0, 0);
            settings.AnonimizationShape = AnonimizationShape.Rectangle;
            settings.LoggingLevel = LoggingLevel.None;
        });

        _outputPath = Path.Combine(Path.GetTempPath(), $"deface-benchmark-{Guid.NewGuid():N}.png");
    }

    [Benchmark]
    public int DetectFaces()
    {
        var result = _defaceService.ProcessImage(TestResources.TestResources.Photo4, _outputPath);
        return result.FaceThreshold > 0 ? 1 : 0;
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        if (File.Exists(_outputPath))
        {
            File.Delete(_outputPath);
        }
    }
}