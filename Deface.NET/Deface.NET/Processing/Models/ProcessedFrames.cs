using Deface.NET.Graphics.Models;
using Deface.NET.VideoIO.Models;

namespace Deface.NET.Processing.Models;

internal record ProcessedFrames(IEnumerable<Frame> Frames, VideoInfo VideoInfo, TimeSpan ProcessingTime);
