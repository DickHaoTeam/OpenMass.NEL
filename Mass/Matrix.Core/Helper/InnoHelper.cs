using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Mass.Common.Extensions;
using Serilog;

namespace Matrix.Core.Helper;

public static class InnoHelper
{
    private static ILogger Logger { get; } = Log.Logger.Category("InnoUnpack");

    public static async Task Unpack(string target, string output, Action<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Logger.Debug("Extract '{Path}' To '{Target}'", target, output);
        var lastProgress = -1;

        void Progress(int percent)
        {
            if (percent != lastProgress)
            {
                progress?.Invoke(percent);
                lastProgress = percent;
            }
        }

        var innoUnpackerPath = Path.Combine("resources", "innounp", "innounp.exe");
        using var infoProcess = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = innoUnpackerPath,
                Arguments = "-v \"" + target + "\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            },
            EnableRaisingEvents = true
        };
        infoProcess.Start();
        var text = await infoProcess.StandardOutput.ReadToEndAsync();
        if (text.Contains("Can not open or read the specified file")) throw new Exception("目标文件不存在");
        if (text.Contains("not an Inno Setup")) throw new Exception("文件不是 Inno Setup");
        string[] array = [.. text.Split(["\n", "\r"], StringSplitOptions.RemoveEmptyEntries).Skip(3).SkipLast(1)];
        var total = array.Length;
        using var unpackProcess = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = innoUnpackerPath,
                Arguments = $"-b -x -d\"{output}\" \"{target}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            },
            EnableRaisingEvents = true
        };
        unpackProcess.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null)
            {
                var match = Regex.Match(e.Data, "#(\\d+)");
                if (match.Success && int.TryParse(match.Groups[1].Value, out var result))
                    Progress(result * 100 / total);
            }
        };
        unpackProcess.Start();
        unpackProcess.BeginOutputReadLine();
        await using (cancellationToken.Register(() =>
                     {
                         try
                         {
                             if (!unpackProcess.HasExited) unpackProcess.Kill(true);
                         }
                         catch
                         {
                         }
                     }))
        {
            await unpackProcess.WaitForExitAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Progress(100);
        }
    }
}
