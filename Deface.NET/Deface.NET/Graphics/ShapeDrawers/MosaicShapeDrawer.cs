using Deface.NET.Graphics.Interfaces;
using Deface.NET.Graphics.Models;
using Deface.NET.ObjectDetection;
using SkiaSharp;

namespace Deface.NET.Graphics.ShapeDrawers;

internal class MosaicShapeDrawer(Settings settings) : IShapeDrawer
{
    private readonly Settings _settings = settings;

    private const int MosaicDivisionFactor = 20;

    public Frame Draw(Frame frame, List<DetectedObject> objects)
    {
        if (objects.Count == 0)
        {
            return frame;
        }

        var bitmap = (SKBitmap)frame;
        var (mosaicW, mosaicH) = GetMosaicSize(frame);
        var isEllipse = _settings.AnonimizationShape == AnonimizationShape.Ellipse;

        unsafe
        {
            var basePtr = (byte*)bitmap.GetPixels();
            var stride = bitmap.RowBytes;
            var imgWidth = bitmap.Width;
            var imgHeight = bitmap.Height;

            foreach (var obj in objects)
            {
                var x1 = Math.Clamp(obj.X1, 0, imgWidth);
                var y1 = Math.Clamp(obj.Y1, 0, imgHeight);
                var x2 = Math.Clamp(obj.X2, 0, imgWidth);
                var y2 = Math.Clamp(obj.Y2, 0, imgHeight);

                var rectW = x2 - x1;
                var rectH = y2 - y1;
                if (rectW <= 0 || rectH <= 0)
                {
                    continue;
                }

                var blockW = Math.Max(2, rectW / Math.Max(1, mosaicW));
                var blockH = Math.Max(2, rectH / Math.Max(1, mosaicH));

                var cx = (obj.X1 + obj.X2) * 0.5f;
                var cy = (obj.Y1 + obj.Y2) * 0.5f;
                var invRx2 = 1f / Math.Max(1f, (obj.X2 - obj.X1) * 0.5f);
                invRx2 *= invRx2;
                var invRy2 = 1f / Math.Max(1f, (obj.Y2 - obj.Y1) * 0.5f);
                invRy2 *= invRy2;

                for (int by = y1; by < y2; by += blockH)
                {
                    var bEndY = Math.Min(by + blockH, y2);

                    for (int bx = x1; bx < x2; bx += blockW)
                    {
                        var bEndX = Math.Min(bx + blockW, x2);

                        int sumB = 0, sumG = 0, sumR = 0, sumA = 0, count = 0;

                        for (int y = by; y < bEndY; y++)
                        {
                            byte* row = basePtr + y * stride + bx * 4;
                            for (int x = bx; x < bEndX; x++)
                            {
                                sumB += row[0];
                                sumG += row[1];
                                sumR += row[2];
                                sumA += row[3];
                                row += 4;
                                count++;
                            }
                        }

                        if (count == 0)
                        {
                            continue;
                        }

                        byte avgB = (byte)(sumB / count);
                        byte avgG = (byte)(sumG / count);
                        byte avgR = (byte)(sumR / count);
                        byte avgA = (byte)(sumA / count);

                        for (int y = by; y < bEndY; y++)
                        {
                            float dy = y + 0.5f - cy;
                            float dyTerm = dy * dy * invRy2;
                            byte* row = basePtr + y * stride + bx * 4;

                            for (int x = bx; x < bEndX; x++)
                            {
                                if (isEllipse)
                                {
                                    float dx = x + 0.5f - cx;
                                    if (dx * dx * invRx2 + dyTerm > 1f)
                                    {
                                        row += 4;
                                        continue;
                                    }
                                }

                                row[0] = avgB;
                                row[1] = avgG;
                                row[2] = avgR;
                                row[3] = avgA;
                                row += 4;
                            }
                        }
                    }
                }
            }
        }

        return frame;
    }

    private static (int SizeW, int SizeH) GetMosaicSize(Frame frame)
    {
        var longerSide = Math.Max(frame.Width, frame.Height);
        var mosaicSize = Math.Max(1, longerSide / MosaicDivisionFactor);

        var mosaicWidth = Math.Max(1, frame.Width / mosaicSize);
        var mosaicHeight = Math.Max(1, frame.Height / mosaicSize);

        return (mosaicWidth, mosaicHeight);
    }
}
