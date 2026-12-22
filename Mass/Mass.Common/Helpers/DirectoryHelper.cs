using System;
using System.IO;
using System.Linq;
using Mass.Common.Extensions;
using Serilog;

namespace Mass.Common.Helpers;

public static class DirectoryHelper
{
    private static ILogger Logger { get; } = Log.Logger.Category("Directory");

    public static string Search(string rootPath, string fileName)
    {
        var enumerationOptions = new EnumerationOptions
        {
            IgnoreInaccessible = true,
            RecurseSubdirectories = true,
            MaxRecursionDepth = 10,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System
        };
        try
        {
            return Directory.EnumerateFiles(rootPath, fileName, enumerationOptions).AsParallel()
                .WithDegreeOfParallelism(Environment.ProcessorCount)
                .FirstOrDefault() ?? string.Empty;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    public static void Create(string dir, bool log = true)
    {
        if (!Directory.Exists(dir))
        {
            if (log) Logger.Debug("Directory '{Path}' does not exist. Attempting to create it.", dir);
            Directory.CreateDirectory(dir);
        }
    }

    public static void Delete(string dir)
    {
        if (Directory.Exists(dir))
        {
            ClearReadOnly(dir);
            Directory.Delete(dir, true);
        }
    }

    public static void ClearReadOnly(string dir)
    {
        if (Directory.Exists(dir))
        {
            var directoryInfo = new DirectoryInfo(dir);
            directoryInfo.Attributes &= ~FileAttributes.ReadOnly;
            var files = directoryInfo.GetFiles("*", SearchOption.AllDirectories);
            for (var i = 0; i < files.Length; i++) files[i].Attributes &= ~FileAttributes.ReadOnly;
            var directories = directoryInfo.GetDirectories("*", SearchOption.AllDirectories);
            for (var i = 0; i < directories.Length; i++) directories[i].Attributes &= ~FileAttributes.ReadOnly;
        }
    }

    public static void Copy(string src, string dest)
    {
        if (!Directory.Exists(src))
        {
            Logger.Warning(
                "Skipped copying directory from {Source} to {Destination} because the source directory does not exist",
                src, dest);
            return;
        }

        ClearReadOnly(src);
        ClearReadOnly(dest);
        Create(dest, false);
        var files = Directory.GetFiles(src);
        foreach (var obj in files)
        {
            var fileName = Path.GetFileName(obj);
            var destFileName = Path.Combine(dest, fileName);
            File.Copy(obj, destFileName, true);
        }

        files = Directory.GetDirectories(src);
        foreach (var obj2 in files)
        {
            var fileName2 = Path.GetFileName(obj2);
            var dest2 = Path.Combine(dest, fileName2);
            Copy(obj2, dest2);
        }
    }

    public static void Move(string src, string dest)
    {
        DirectoryInfo source;
        if (Directory.Exists(src))
        {
            source = new DirectoryInfo(src);
            if (source.Parent == null) throw new IOException("Cannot move a filesystem root.");
            MoveContents(source, new DirectoryInfo(dest));
        }
        else
        {
            Logger.Warning(
                "Skipped moving directory from {Source} to {Destination} because the source directory does not exist",
                src, dest);
        }

        void MoveContents(object from, object to)
        {
            var relativePath = Path.GetRelativePath(source.FullName, ((FileSystemInfo)to).FullName);
            if (!Path.IsPathRooted(relativePath) && relativePath != ".." &&
                !relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new IOException("Cannot move a directory into itself.");
            if ((((FileSystemInfo)from).Attributes & FileAttributes.ReparsePoint) == 0 &&
                (!((FileSystemInfo)to).Exists || (((FileSystemInfo)to).Attributes & FileAttributes.ReparsePoint) == 0))
            {
                ((DirectoryInfo)to).Create();
                var files = ((DirectoryInfo)from).GetFiles();
                foreach (var fileInfo in files)
                {
                    var fileInfo2 = new FileInfo(Path.Combine(((FileSystemInfo)to).FullName, fileInfo.Name));
                    if (fileInfo2.Exists && fileInfo2.IsReadOnly) fileInfo2.IsReadOnly = false;
                    if (fileInfo.IsReadOnly) fileInfo.IsReadOnly = false;
                    File.Move(fileInfo.FullName, fileInfo2.FullName, true);
                }

                var directories = ((DirectoryInfo)from).GetDirectories();
                foreach (var directoryInfo in directories)
                    MoveContents(directoryInfo,
                        new DirectoryInfo(Path.Combine(((FileSystemInfo)to).FullName, directoryInfo.Name)));
                ((FileSystemInfo)from).Attributes &= ~FileAttributes.ReadOnly;
                ((FileSystemInfo)from).Delete();
                return;
            }

            throw new IOException(
                $"Cannot merge linked directories: '{((FileSystemInfo)from).FullName}' -> '{((FileSystemInfo)to).FullName}'.");
        }
    }
}
