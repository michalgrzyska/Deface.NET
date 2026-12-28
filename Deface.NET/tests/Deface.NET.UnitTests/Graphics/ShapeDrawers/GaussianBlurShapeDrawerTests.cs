using Deface.NET.Graphics.Interfaces;
using Deface.NET.Graphics.Models;
using Deface.NET.Graphics.ShapeDrawers;
using Deface.NET.UnitTests._TestsConfig;
using Deface.NET.UnitTests.Graphics.Helpers;
using Shouldly;

namespace Deface.NET.UnitTests.Graphics.ShapeDrawers;

[Collection(nameof(SettingsCollection))]
public class GaussianBlurShapeDrawerTests(SettingsFixture settingsFixture)
    : ShapeDrawerTestsBase(settingsFixture)
{
    protected override AnonimizationMethod AnonimizationMethod => AnonimizationMethod.GaussianBlur;

    internal override IShapeDrawer GetShapeDrawer(Settings settings)
    {
        return new GaussianBlurShapeDrawer(settings);
    }

    internal override Frame GetTestFrame()
    {
        return TestFrameHelper.GetTestFrameWithMesh();
    }

    internal override void ValidateWholeFramePixel(PixelData pixel)
    {
        byte white = 255;
        byte black = 0;

        pixel.R.ShouldBeOneOf(black, white);
        pixel.G.ShouldBeOneOf(black, white);
        pixel.B.ShouldBeOneOf(black, white);
    }

    internal override void ValidatePixel(PixelData pixel, Settings settings)
    {
        var pixelGrayValue = (pixel.R + pixel.G + pixel.B) / 3.0;
        pixelGrayValue.ShouldBeGreaterThan(0);
        pixelGrayValue.ShouldBeLessThan(255);
    }

    [Theory]
    [InlineData(AnonimizationShape.Ellipse)]
    [InlineData(AnonimizationShape.Rectangle)]
    public void DrawObject_OutOfBoundsBox_ClampsAndDoesNotThrow(AnonimizationShape shape)
    {
        WithTestData(shape, (_, frame, drawer) =>
        {
            List<Deface.NET.ObjectDetection.DetectedObject> objects =
            [
                new(-20, -20, 60, 60, 1, IsResized: true),
                new(frame.Width - 40, frame.Height - 40, frame.Width + 20, frame.Height + 20, 1, IsResized: true)
            ];

            var action = () => drawer.Draw(frame, objects);
            action.ShouldNotThrow();
        });
    }
}
