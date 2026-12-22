using System.IO;
using System.IO.Compression;

namespace Mass.Common.Extensions;

public static class ZipExtensions
{
    public static byte[] ZipCompress(this byte[] bytes)
    {
        using MemoryStream memoryStream = new();
        using (var gZipStream = new GZipStream(memoryStream, CompressionMode.Compress))
        {
            gZipStream.Write(bytes, 0, bytes.Length);
        }

        return memoryStream.ToArray();
    }

    public static byte[] ZipDecompress(this byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var gZipStream = new GZipStream(stream, CompressionMode.Decompress);
        using MemoryStream memoryStream = new();
        gZipStream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }
}
