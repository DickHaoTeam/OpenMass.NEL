using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Mass.Common.Extensions;
using Serilog;

namespace Mass.Common.Helpers;

public static class FileHelper
{
    private static ILogger Logger { get; } = Log.Logger.Category("File");

    public static async Task WriteAllBytesAsync(string path, byte[] content)
    {
        EnsureDirectory(path);
        await File.WriteAllBytesAsync(path, content);
    }

    public static void WriteAllText(string path, string content)
    {
        EnsureDirectory(path);
        File.WriteAllText(path, content);
    }

    public static async Task WriteAllTextAsync(string path, string content)
    {
        EnsureDirectory(path);
        await File.WriteAllTextAsync(path, content);
    }

    public static async Task WriteAllLinesAsync(string path, IEnumerable<string> contents)
    {
        EnsureDirectory(path);
        await File.WriteAllLinesAsync(path, contents);
    }

    public static void WriteAllLines(string path, IEnumerable<string> contents)
    {
        EnsureDirectory(path);
        File.WriteAllLines(path, contents);
    }

    public static void WriteAllLines(string path, IEnumerable<string> contents, Encoding encoding)
    {
        EnsureDirectory(path);
        File.WriteAllLines(path, contents, encoding);
    }

    private static void EnsureDirectory(object filePath)
    {
        var directoryName = Path.GetDirectoryName((string?)filePath);
        if (!string.IsNullOrEmpty(directoryName))
            DirectoryHelper.Create(directoryName);
        else
            Logger.Warning("Failed to resolve the directory name for path '{Path}'.", (string)filePath);
    }

    public static string? ReadAllText(string path)
    {
        if (!File.Exists(path)) return null;
        return File.ReadAllText(path);
    }

    public static async Task<byte[]?> ReadAllBytesAsync(string path)
        => !File.Exists(path) ? null : await File.ReadAllBytesAsync(path);

    public static void Copy(string source, string destination)
    {
        EnsureDirectory(destination);
        File.Copy(source, destination, true);
    }

    public static void Delete(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
        else
            Logger.Debug("Attempted to delete '{Path}', but the file does not exist.", path);
    }

    public static string ComputeSha1(string filePath)
        => File.ReadAllBytes(filePath).Sha1Hex();

    public static string ComputeMd5(string filePath)
        => File.ReadAllBytes(filePath).Md5Hex();
}
