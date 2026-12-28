using Deface.NET.Graphics.Models;
using Deface.NET.VideoIO.Models;

namespace Deface.NET.VideoIO;

internal class VideoStreamProcessor
{
    private const int RingBufferSlots = 8;

    private readonly int _frameSize;
    private readonly byte[][] _buffers;
    private int _slotIndex;

    public VideoStreamProcessor(VideoInfo videoInfo)
    {
        _frameSize = videoInfo.Width * videoInfo.Height * Frame.ChannelsCount;
        _buffers = new byte[RingBufferSlots][];
        for (int i = 0; i < RingBufferSlots; i++)
        {
            _buffers[i] = new byte[_frameSize];
        }
    }

    public IEnumerable<byte[]> ReadFrames(Stream stream)
    {
        if (_frameSize == 0)
        {
            yield break;
        }

        while (true)
        {
            var buffer = _buffers[_slotIndex];
            var totalBytesRead = 0;

            while (totalBytesRead < _frameSize)
            {
                var bytesRead = stream.Read(buffer, totalBytesRead, _frameSize - totalBytesRead);
                if (bytesRead == 0)
                {
                    yield break;
                }

                totalBytesRead += bytesRead;
            }

            _slotIndex = (_slotIndex + 1) % RingBufferSlots;
            yield return buffer;
        }
    }

    public List<byte[]> ReadAllFrames(Stream stream)
    {
        return ReadFrames(stream).ToList();
    }
}
