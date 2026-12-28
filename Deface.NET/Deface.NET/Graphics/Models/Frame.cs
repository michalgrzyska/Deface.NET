using Deface.NET.Graphics.Interfaces;
using SkiaSharp;

namespace Deface.NET.Graphics.Models;

internal sealed class Frame : IDisposable, ISize
{
    private readonly SKBitmap _bitmap;

    public const int ChannelsCount = 4;

    public int Width => _bitmap.Width;
    public int Height => _bitmap.Height;
    public byte[] Bytes => _bitmap.Bytes;

    public unsafe void WriteBytesTo(Stream stream)
    {
        var bytes = new ReadOnlySpan<byte>((void*)_bitmap.GetPixels(), _bitmap.ByteCount);
        stream.Write(bytes);
    }

    private Frame(SKBitmap bitmap)
    {
        _bitmap = bitmap;
    }

    public void Dispose() => _bitmap.Dispose();

    public Pixel GetPixel(int x, int y)
    {
        var pixel = _bitmap.GetPixel(x, y);
        return new(pixel.Red, pixel.Green, pixel.Blue);
    }

    public byte[] ToByteArray(ImageFormat imageFormat)
    {
        using var pixmap = _bitmap.PeekPixels();
        using var data = pixmap.Encode(imageFormat.Format, imageFormat.Quality)
            ?? throw new InvalidOperationException("Failed to encode image.");

        return data.ToArray();
    }

    public Frame AsRescaledWithPadding(int targetWidth, int targetHeight)
    {
        var scale = Math.Min((float)targetWidth / Width, (float)targetHeight / Height);

        var scaledWidth = (int)(Width * scale);
        var scaledHeight = (int)(Height * scale);

        var offsetX = (targetWidth - scaledWidth) / 2;
        var offsetY = (targetHeight - scaledHeight) / 2;

        SKBitmap outputBitmap = new(targetWidth, targetHeight);

        using SKCanvas canvas = new(outputBitmap);

        canvas.Clear(SKColors.Black);
        canvas.DrawBitmap(_bitmap, new SKRect(offsetX, offsetY, offsetX + scaledWidth, offsetY + scaledHeight), new SKSamplingOptions(SKFilterMode.Nearest, SKMipmapMode.None));

        return new(outputBitmap);
    }

    public static explicit operator SKBitmap(Frame frame) => frame._bitmap;
    public static explicit operator Frame(SKBitmap bitmap) => new(bitmap);
}
