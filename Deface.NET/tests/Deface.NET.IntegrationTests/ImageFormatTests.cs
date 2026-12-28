using Deface.NET.IntegrationTests.Helpers;

namespace Deface.NET.IntegrationTests;

public class ImageFormatTests : BaseIntegrationTest
{
    [Fact]
    public void ProcessImage_SettingPngFormat_ShouldSaveFileAsPng()
    {
        ProcessingResult result = default;

        try
        {
            var deface = DefaceService(options =>
            {
                options.ImageFormat = ImageFormat.Png;
            });

            result = deface.ProcessImage(TestResources.TestResources.Photo1, "output.png");

            Path.GetExtension(result.OutputFile).ShouldBe(".png");
        }
        finally
        {
            CleanupFiles(result?.OutputFile);
        }
    }

    [Fact]
    public void ProcessImage_SettingJpegFormat_ShouldSaveFileAsJpeg()
    {
        ProcessingResult result = default;

        try
        {
            var deface = DefaceService(options =>
            {
                options.ImageFormat = ImageFormat.Jpeg();
            });

            result = deface.ProcessImage(TestResources.TestResources.Photo1, "output.jpg");

            Path.GetExtension(result.OutputFile).ShouldBe(".jpg");
        }
        finally
        {
            CleanupFiles(result?.OutputFile);
        }
    }

    [Fact]
    public void ProcessImage_SettingPngFormat_TempPngFileShouldExist()
    {
        ProcessingResult result = default;

        try
        {
            var deface = DefaceService(options =>
            {
                options.ImageFormat = ImageFormat.Png;
            });

            result = deface.ProcessImage(TestResources.TestResources.Photo2, "output.png");

            File.Exists(result.OutputFile).ShouldBeTrue();
        }
        finally
        {
            CleanupFiles(result?.OutputFile);
        }
    }

    [Fact]
    public void ProcessImage_SettingPngFormat_TempJpegFileShouldExist()
    {
        ProcessingResult result = default;

        try
        {
            var deface = DefaceService(options =>
            {
                options.ImageFormat = ImageFormat.Jpeg();
            });

            result = deface.ProcessImage(TestResources.TestResources.Photo2, "output.jpg");

            File.Exists(result.OutputFile).ShouldBeTrue();
        }
        finally
        {
            CleanupFiles(result?.OutputFile);
        }
    }

    [Fact]
    public void ProcessImages_MultipleFiles_ShouldSaveAllOutputs()
    {
        var outputDir = Path.Combine(Path.GetTempPath(), $"deface-int-batch-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDir);

        try
        {
            var deface = DefaceService(options =>
            {
                options.AnonimizationMethod = AnonimizationMethod.GaussianBlur;
                options.AnonimizationShape = AnonimizationShape.Ellipse;
            });

            var results = deface.ProcessImages(TestResources.TestResources.PhotosDir, outputDir).ToList();

            results.Count.ShouldBeGreaterThan(0);
            results.ShouldAllBe(r => File.Exists(r.OutputFile) && new FileInfo(r.OutputFile).Length > 0);
        }
        finally
        {
            if (Directory.Exists(outputDir))
            {
                Directory.Delete(outputDir, recursive: true);
            }
        }
    }
}
