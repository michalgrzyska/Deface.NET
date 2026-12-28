using SkiaSharp;
using System.Runtime.InteropServices;

namespace Deface.NET.Graphics;

internal static class GraphicsHelper
{
    public static SKBitmap CreateBitmapFromBgra(byte[] bgraData, int width, int height)
    {
        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

        if (bgraData.Length == info.BytesSize && info.BytesSize > 0)
        {
            var handle = GCHandle.Alloc(bgraData, GCHandleType.Pinned);
            var bitmap = new SKBitmap();

            if (bitmap.InstallPixels(info, handle.AddrOfPinnedObject(), info.RowBytes, static (_, ctx) => GCHandle.FromIntPtr((nint)ctx!).Free(), GCHandle.ToIntPtr(handle)))
            {
                return bitmap;
            }

            handle.Free();
            bitmap.Dispose();
        }

        SKBitmap fallback = new(info);
        var pixelPtr = fallback.GetPixels();
        Marshal.Copy(bgraData, 0, pixelPtr, bgraData.Length);

        return fallback;
    }
}
