using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Mass.Common.Extensions;
using Serilog;

namespace Mass.Game.Launcher.Helpers;

public static class CompressionHelper
{
    private static ILogger Logger { get; } = Log.Logger.Category("Compression");

    public static async Task ExtractAllAsync(List<(string archivePath, string outputDir)> extractList, Action<int>? progress = null, CancellationToken cancellationToken = default)
    {
        var total = extractList.Count;
        var completed = 0;
        foreach (var (archivePath, outputDir) in extractList)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await ExtractAsync(archivePath, outputDir, (int p) =>
            {
                var value = (int)((completed + p / 100.0) / total * 100.0);
                progress?.Invoke(value);
            }, cancellationToken);
            completed++;
            progress?.Invoke((int)(completed / (double)total * 100.0));
        }
    }

    public static async Task ExtractAsync(string archivePath, string outputDir, Action<int> progress, CancellationToken cancellationToken = default)
    {
        Logger.Debug("Extract '{Path}' To '{Target}'", archivePath, outputDir);
        var arguments = $"x \"{archivePath}\" -r -y -o\"{outputDir}\" -bsp1";
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "resources", "7z", "7za.exe"),
                Arguments = arguments,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            },
            EnableRaisingEvents = true
        };
        process.OutputDataReceived += (object _, DataReceivedEventArgs e) =>
        {
            if (e.Data != null)
            {
                Match match = Regex.Match(e.Data, "(\\d+)%");
                if (match.Success && int.TryParse(match.Groups[1].Value, out var result))
                {
                    progress(result);
                }
            }
        };
        process.Start();
        process.BeginOutputReadLine();
        await using CancellationTokenRegistration registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
            }
        });
        await process.WaitForExitAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        progress(100);
    }
}
