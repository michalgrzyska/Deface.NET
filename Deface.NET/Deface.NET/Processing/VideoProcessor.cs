using Deface.NET.Configuration.Provider.Interfaces;
using Deface.NET.Graphics.Interfaces;
using Deface.NET.Graphics.Models;
using Deface.NET.Logging;
using Deface.NET.ObjectDetection;
using Deface.NET.Processing.Models;
using Deface.NET.VideoIO.Helpers;
using Deface.NET.VideoIO.Interfaces;
using Deface.NET.VideoIO.Models;
using System.Diagnostics;

namespace Deface.NET.Processing;

internal sealed class VideoProcessor
: IVideoProcessor
{
    private readonly IDLogger<IDefaceService> _logger;
    private readonly IObjectDetector _detector;
    private readonly IVideoWriter _videoWriter;
    private readonly IVideoReader _videoReader;
    private readonly IShapeDrawerProvider _shapeDrawerProvider;
    private readonly IFrameCreator _frameCreator;
    private readonly Settings _settings;

    private List<DetectedObject> _lastDetectedObjects = [];

    public VideoProcessor(
        IScopedSettingsProvider settingsProvider,
        IDLogger<IDefaceService> logger,
        IObjectDetector detector,
        IVideoWriter videoWriter,
        IVideoReader videoReader,
        IShapeDrawerProvider shapeDrawerProvider,
        IFrameCreator frameCreator,
        IVideoEncoderChecker videoEncoderChecker)
    {
        _logger = logger;
        _detector = detector;
        _videoWriter = videoWriter;
        _videoReader = videoReader;
        _shapeDrawerProvider = shapeDrawerProvider;
        _frameCreator = frameCreator;
        _settings = settingsProvider.Settings;

        videoEncoderChecker.CheckFfmpegCodecs();
    }

    public ProcessingResult Process(string inputPath, string outputPath)
    {
        LogProcessingStarted(inputPath);
        var stopwatch = Stopwatch.StartNew();
        var processedFrames = GetProcessedFrames(inputPath);

        LogSavingVideo(inputPath);

        var targetOutputPath = GetTargetOutputPath(outputPath, _settings.EncodingCodec);

        _videoWriter.WriteVideo(processedFrames.Frames, processedFrames.VideoInfo, targetOutputPath);
        stopwatch.Stop();
        processedFrames = processedFrames with { ProcessingTime = stopwatch.Elapsed };

        LogVideoProcessed(inputPath, processedFrames, targetOutputPath);
        return GetProcessingResult(inputPath, targetOutputPath, processedFrames);
    }

    private ProcessedFrames GetProcessedFrames(string inputPath)
    {
        var progressLogger = _logger.GetProgressLogger();
        progressLogger.Start();

        var videoReadResult = _videoReader.ReadVideo(inputPath);
        var processedFrames = ProcessFrames(videoReadResult.Frames, videoReadResult.VideoInfo, progressLogger);

        return new(processedFrames, videoReadResult.VideoInfo, TimeSpan.Zero);
    }

    private IEnumerable<Frame> ProcessFrames(IEnumerable<byte[]> frames, VideoInfo videoInfo, DProgressLogger<IDefaceService> progressLogger)
    {
        var frameIndex = 0;

        foreach (var frameBytes in frames)
        {
            frameIndex++;
            using var processedFrame = ProcessFrame(frameBytes, videoInfo, frameIndex - 1);

            progressLogger.Log(frameIndex, "Processing video frames", videoInfo.TotalFrames);

            yield return processedFrame;
        }

        progressLogger.Stop();
    }

    private static string GetTargetOutputPath(string outputPath, EncodingCodec encodingCodec)
    {
        var extension = CodecHelper.GetCodecExtension(encodingCodec);
        return Path.ChangeExtension(outputPath, extension);
    }

    private Frame ProcessFrame(byte[] frameBytes, VideoInfo videoInfo, int index)
    {
        var frame = _frameCreator.FromBgraArray(frameBytes, videoInfo.Width, videoInfo.Height);

        try
        {
            if (index % _settings.RunDetectionEachNFrames == 0)
            {
                _lastDetectedObjects = _detector.Detect(frame, _settings);
            }

            var processedFrame = _shapeDrawerProvider.ShapeDrawer.Draw(frame, _lastDetectedObjects);

            if (!ReferenceEquals(frame, processedFrame))
            {
                frame.Dispose();
            }

            return processedFrame;
        }
        catch
        {
            frame.Dispose();
            throw;
        }
    }

    private ProcessingResult GetProcessingResult(string inputPath, string outputPath, ProcessedFrames processedFrames)
    {
        return new(
            inputPath, 
            outputPath, 
            processedFrames.ProcessingTime, 
            _settings.FaceThreshold, 
            _settings.LicensePlateThreshold, 
            processedFrames.VideoInfo.AverageFps);
    }

    private void LogProcessingStarted(string inputPath) => _logger.LogBasic("Video processing started for \"{InputPath}\"", inputPath);

    private void LogSavingVideo(string inputPath) => _logger.LogDetailed("Saving processed video \"{InputPath}\" to a destinate location", inputPath);

    private void LogVideoProcessed(string inputPath, ProcessedFrames processedFrames, string outputPath) =>
        _logger.LogBasic("Video \"{InputPath}\" processed in {Time} and saved to \"{OutputPath}\"", inputPath, processedFrames.ProcessingTime, outputPath);
}
