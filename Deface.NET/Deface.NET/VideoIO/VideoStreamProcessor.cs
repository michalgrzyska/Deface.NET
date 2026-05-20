using Deface.NET.Graphics.Models;
using Deface.NET.VideoIO.Models;

namespace Deface.NET.VideoIO;

internal class VideoStreamProcessor
{
    private readonly int _frameSize;

    private readonly byte[] _buffer = [];
    private int _totalBytesRead = 0;

    public VideoStreamProcessor(VideoInfo videoInfo)
    {
        _frameSize = videoInfo.Width * videoInfo.Height * Frame.ChannelsCount;

        _buffer = new byte[_frameSize];
    }

    public IEnumerable<byte[]> ReadFrames(Stream stream)
    {
        while (true)
        {
            var bytesRead = stream.Read(_buffer, _totalBytesRead, _frameSize - _totalBytesRead);

            if (bytesRead == 0)
            {
                break;
            }

            _totalBytesRead += bytesRead;

            while (_totalBytesRead >= _frameSize)
            {
                var frame = GetFrame();
                yield return frame;
            }
        }
    }

    public List<byte[]> ReadAllFrames(Stream stream)
    {
        return ReadFrames(stream).ToList();
    }

    private byte[] GetFrame()
    {
        _totalBytesRead = 0;
        return _buffer;
    }
}
