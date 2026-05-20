using Deface.NET;
using Deface.NET.TestResources;

var inputPath = Path.Combine(AppContext.BaseDirectory, TestResources.Video_Short_640_360_24fps);
var outputDirectory = Path.Combine(Path.GetTempPath(), "Deface.NET.Playground");
Directory.CreateDirectory(outputDirectory);

var outputPath = Path.Combine(outputDirectory, "result.mp4");

IDefaceService defaceService = DefaceProvider.GetDefaceService(options =>
{
    options.AnonimizationMethod = AnonimizationMethod.Color(255, 0, 0);
    options.AnonimizationShape = AnonimizationShape.Rectangle;
    options.EncodingCodec = EncodingCodec.H264;
    options.FaceThreshold = 0.8f;
    options.LicensePlateThreshold = 0.8f;
    options.DisableLicensePlateDetection = true;
    options.FFMpegPath = "C:\\NReco\\ffmpeg\\ffmpeg.exe";
    options.FFProbePath = "C:\\NReco\\ffmpeg\\ffprobe.exe";

});

var result = defaceService.ProcessVideo(inputPath, outputPath);
//var result = defaceService.ProcessImage(TestResources.Car1, "C://result.jpg");
