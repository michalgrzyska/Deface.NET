using Deface.NET;
using System.Diagnostics;

var branchLabel = args.Length > 0 ? args[0] : "perf";
var inputPath = @"C:\Users\mihax\Downloads\test.mp4";
var resultsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "results");
Directory.CreateDirectory(resultsDir);

IDefaceService CreateService(Hardware hw) => DefaceProvider.GetDefaceService(options =>
{
    options.Hardware = hw;
    options.AnonimizationMethod = AnonimizationMethod.GaussianBlur;
    options.AnonimizationShape = AnonimizationShape.Ellipse;
    options.EncodingCodec = EncodingCodec.H264;
    options.FaceThreshold = 0.5f;
    options.LicensePlateThreshold = 0.5f;
    options.LoggingLevel = LoggingLevel.None;
    options.HideCommercialFeaturesInfo = true;
    if (File.Exists(@"C:\NReco\ffmpeg\ffmpeg.exe"))
    {
        options.FFMpegPath = @"C:\NReco\ffmpeg\ffmpeg.exe";
        options.FFProbePath = @"C:\NReco\ffmpeg\ffprobe.exe";
    }
});

var cpuService = CreateService(Hardware.Cpu());
var gpuService = CreateService(Hardware.Cuda(0));

(string Name, IDefaceService Service, Action<Settings> Configure)[] scenarios =
[
    ("CPU_FaceOnly_GaussianBlur", cpuService, o => { o.DisableFaceDetection = false; o.DisableLicensePlateDetection = true; o.AnonimizationMethod = AnonimizationMethod.GaussianBlur; o.AnonimizationShape = AnonimizationShape.Ellipse; }),
    ("GPU_FaceOnly_GaussianBlur", gpuService, o => { o.DisableFaceDetection = false; o.DisableLicensePlateDetection = true; o.AnonimizationMethod = AnonimizationMethod.GaussianBlur; o.AnonimizationShape = AnonimizationShape.Ellipse; }),
    ("GPU_PlatesOnly_GaussianBlur", gpuService, o => { o.DisableFaceDetection = true; o.DisableLicensePlateDetection = false; o.AnonimizationMethod = AnonimizationMethod.GaussianBlur; o.AnonimizationShape = AnonimizationShape.Ellipse; }),
    ("GPU_FaceAndPlates_GaussianBlur", gpuService, o => { o.DisableFaceDetection = false; o.DisableLicensePlateDetection = false; o.AnonimizationMethod = AnonimizationMethod.GaussianBlur; o.AnonimizationShape = AnonimizationShape.Ellipse; }),
    ("GPU_FaceOnly_Mosaic", gpuService, o => { o.DisableFaceDetection = false; o.DisableLicensePlateDetection = true; o.AnonimizationMethod = AnonimizationMethod.Mosaic; o.AnonimizationShape = AnonimizationShape.Ellipse; }),
    ("GPU_FaceOnly_Color", gpuService, o => { o.DisableFaceDetection = false; o.DisableLicensePlateDetection = true; o.AnonimizationMethod = AnonimizationMethod.Color(0, 0, 0); o.AnonimizationShape = AnonimizationShape.Rectangle; }),
];

Console.WriteLine($"=== BRANCH: {branchLabel} (1920x1080, 611 frames, 30 fps) ===");
double totalSeconds = 0;

foreach (var (name, service, configure) in scenarios)
{
    var outputPath = Path.Combine(resultsDir, $"{branchLabel}__{name}.mp4");
    var sw = Stopwatch.StartNew();
    var result = service.ProcessVideo(inputPath, outputPath, configure);
    sw.Stop();

    totalSeconds += sw.Elapsed.TotalSeconds;
    var fps = 611.0 / sw.Elapsed.TotalSeconds;
    Console.WriteLine($"  {name,-32}: {sw.Elapsed.TotalSeconds,6:F2} s ({fps,5:F1} fps)");
}

Console.WriteLine($"=== {branchLabel} TOTAL (6 runs): {totalSeconds:F2} s ===");
