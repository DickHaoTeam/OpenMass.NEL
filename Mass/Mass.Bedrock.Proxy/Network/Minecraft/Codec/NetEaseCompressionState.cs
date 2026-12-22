using System;
using System.IO;
using System.IO.Compression;
using ICSharpCode.SharpZipLib.Zip.Compression;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Codec;

public sealed class NetEaseCompressionState : IDisposable
{
    private readonly object _gate = new();

    private readonly MemoryStream _compressed = new();

    private readonly DeflateStream _deflater;

    private readonly Inflater _inflater = new(noHeader: true);

    private long _compressedOffset;

    private bool _disposed;

    public NetEaseCompressionState()
    {
        _deflater = new DeflateStream(_compressed, CompressionLevel.Fastest, leaveOpen: true);
    }

    public byte[] Compress(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data, "data");
        if (data.Length == 0)
        {
            return [];
        }
        lock (_gate)
        {
            ThrowIfDisposed();
            _deflater.Write(data, 0, data.Length);
            _deflater.Flush();
            var num = checked((int)(_compressed.Length - _compressedOffset));
            var array = new byte[num];
            Buffer.BlockCopy(_compressed.GetBuffer(), (int)_compressedOffset, array, 0, num);
            _compressedOffset = _compressed.Length;
            return array;
        }
    }

    public byte[] Decompress(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data, "data");
        if (data.Length == 0)
        {
            return [];
        }
        lock (_gate)
        {
            ThrowIfDisposed();
            if (!_inflater.IsNeedingInput)
            {
                throw new InvalidDataException("NetEase Deflate decoder has unconsumed input.");
            }
            _inflater.SetInput(data);
            using MemoryStream memoryStream = new();
            var buffer = new byte[8192];
            while (true)
            {
                var num = _inflater.Inflate(buffer);
                if (num <= 0)
                {
                    break;
                }
                memoryStream.Write(buffer, 0, num);
            }
            if (_inflater.IsNeedingDictionary)
            {
                throw new InvalidDataException("NetEase Deflate stream unexpectedly requested a dictionary.");
            }
            if (!_inflater.IsNeedingInput)
            {
                if (_inflater.IsFinished)
                {
                    throw new InvalidDataException("NetEase Deflate stream ended unexpectedly.");
                }
                throw new InvalidDataException("NetEase Deflate decoder made no progress.");
            }
            return memoryStream.ToArray();
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _deflater.Dispose();
            _compressed.Dispose();
            _disposed = true;
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
