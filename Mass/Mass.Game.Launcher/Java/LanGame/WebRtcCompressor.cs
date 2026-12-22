using System;
using System.IO;
using ICSharpCode.SharpZipLib.Zip.Compression;

namespace Mass.Game.Launcher.Java.LanGame;

public sealed class WebRtcCompressor
{
    private readonly Deflater _deflater = new(-1);

    private readonly Inflater _inflater = new();

    private readonly byte[] _decompressBuffer = new byte[1024];

    private readonly byte[] _compressBuffer = new byte[1024];

    public byte[] Decompress(byte[] data)
    {
        try
        {
            _inflater.SetInput(data);
            using MemoryStream memoryStream = new();
            for (var num = _inflater.Inflate(_decompressBuffer); num > 0; num = _inflater.Inflate(_decompressBuffer))
            {
                memoryStream.Write(_decompressBuffer, 0, num);
            }
            return memoryStream.ToArray();
        }
        catch (Exception exception)
        {
            WebRtc.Logger.Error(exception, "Error decompressing webrtc.");
            return data;
        }
    }

    public byte[] Compress(byte[] data)
    {
        try
        {
            _deflater.SetInput(data);
            _deflater.Flush();
            using MemoryStream memoryStream = new();
            for (var num = _deflater.Deflate(_compressBuffer); num > 0; num = _deflater.Deflate(_compressBuffer))
            {
                memoryStream.Write(_compressBuffer, 0, num);
            }
            return memoryStream.ToArray();
        }
        catch (Exception exception)
        {
            WebRtc.Logger.Error(exception, "Error compressing webrtc.");
            return data;
        }
    }

    public void Reset()
    {
        _deflater.Finish();
        _inflater.Reset();
    }
}
