using Deface.NET.Graphics.Models;
using Deface.NET.VideoIO.Models;

namespace Deface.NET.VideoIO.Interfaces;

internal interface IVideoWriter
{
    void WriteVideo(IEnumerable<Frame> frames, VideoInfo videoInfo, string outputPath);
}