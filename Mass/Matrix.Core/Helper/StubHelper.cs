using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Matrix.Core.Helper;

public static class StubHelper
{
    private static readonly string StubPath = Path.Combine("resources", "stub", "WPFLauncher.exe");

    public static async Task<Process> StartAsync(string filename, string workingDirectory, string arguments,
        DataReceivedEventHandler? onOutput = null, DataReceivedEventHandler? onError = null)
    {
        var value = Convert.ToBase64String(Encoding.UTF8.GetBytes(filename));
        var value2 = Convert.ToBase64String(Encoding.UTF8.GetBytes(workingDirectory));
        var value3 = Convert.ToBase64String(Encoding.UTF8.GetBytes(arguments));
        var process = new Process
        {
            StartInfo = new ProcessStartInfo(StubPath, $"{value} {value2} {value3}")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            },
            EnableRaisingEvents = true
        };
        var firstLineSource = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstLineReceived = false;
        process.OutputDataReceived += (s, e) =>
        {
            if (!firstLineReceived)
            {
                firstLineReceived = true;
                firstLineSource.TrySetResult(e.Data ?? string.Empty);
            }
            else
            {
                onOutput?.Invoke(s, e);
            }
        };
        if (onError != null) process.ErrorDataReceived += onError;
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        var text = await firstLineSource.Task;
        if (!int.TryParse(text, out var result))
            throw new InvalidOperationException("Stub returned unexpected output: " + text);
        return Process.GetProcessById(result);
    }
}
