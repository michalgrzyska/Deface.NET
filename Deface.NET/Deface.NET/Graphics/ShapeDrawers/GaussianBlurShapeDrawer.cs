using Deface.NET.Graphics.Interfaces;
using Deface.NET.Graphics.Models;
using Deface.NET.ObjectDetection;
using SkiaSharp;

namespace Deface.NET.Graphics.ShapeDrawers;

internal class GaussianBlurShapeDrawer(Settings settings) : IShapeDrawer
{
    private readonly Settings _settings = settings;

    public Frame Draw(Frame frame, List<DetectedObject> objects)
    {
        if (objects.Count == 0)
        {
            return frame;
        }

        var bitmap = (SKBitmap)frame;
        var blurFactor = CalculateBlurFactor(frame);
        var pad = (int)Math.Ceiling(blurFactor * 3);
        var isEllipse = _settings.AnonimizationShape == AnonimizationShape.Ellipse;

        using SKCanvas canvas = new(bitmap);
        using var blurFilter = SKImageFilter.CreateBlur(blurFactor, blurFactor, SKShaderTileMode.Clamp);
        using SKPaint paint = new() { ImageFilter = blurFilter };
        using SKPath? ellipsePath = isEllipse ? new SKPath() : null;
        using var srcPixmap = bitmap.PeekPixels();

        foreach (var obj in objects)
        {
            var left = Math.Clamp(obj.X1, 0, bitmap.Width);
            var top = Math.Clamp(obj.Y1, 0, bitmap.Height);
            var right = Math.Clamp(obj.X2, 0, bitmap.Width);
            var bottom = Math.Clamp(obj.Y2, 0, bitmap.Height);

            if (right <= left || bottom <= top)
            {
                continue;
            }

            var padLeft = Math.Max(0, left - pad);
            var padTop = Math.Max(0, top - pad);
            var padRight = Math.Min(bitmap.Width, right + pad);
            var padBottom = Math.Min(bitmap.Height, bottom + pad);

            var roiRect = new SKRectI(padLeft, padTop, padRight, padBottom);
            using var subPixmap = srcPixmap.ExtractSubset(roiRect);
            if (subPixmap is null)
            {
                continue;
            }

            using SKBitmap roiBitmap = new(roiRect.Width, roiRect.Height, bitmap.ColorType, bitmap.AlphaType);
            subPixmap.ReadPixels(roiBitmap.Info, roiBitmap.GetPixels(), roiBitmap.RowBytes, 0, 0);

            SKRect blurRect = new(obj.X1, obj.Y1, obj.X2, obj.Y2);

            canvas.Save();

            if (isEllipse)
            {
                ellipsePath!.Reset();
                ellipsePath.AddOval(blurRect);
                canvas.ClipPath(ellipsePath);
            }
            else if (_settings.AnonimizationShape == AnonimizationShape.Rectangle)
            {
                canvas.ClipRect(blurRect);
            }

            canvas.DrawBitmap(roiBitmap, padLeft, padTop, paint);
            canvas.Restore();
        }

        return frame;
    }

    private static float CalculateBlurFactor(Frame frame)
    {
        var longerSide = Math.Max(frame.Width, frame.Height);
        return longerSide / 100;
    }
}
