namespace Deface.NET.VideoIO.Models;

internal record VideoReadResult(IEnumerable<byte[]> Frames, VideoInfo VideoInfo);
