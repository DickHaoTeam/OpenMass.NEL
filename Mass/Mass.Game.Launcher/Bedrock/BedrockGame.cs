using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Mass.Application.Models;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Game.Launcher.Paths;
using Serilog;

namespace Mass.Game.Launcher.Bedrock;

public class BedrockGame : GameInstance
{
    private static ILogger Logger { get; } = Log.Logger.Category("BedrockGame");

    private BedrockAuthenticator Authenticator { get; }

    private BedrockGamePath Path { get; }

    private Process? Process { get; set; }

    public bool HasExited { get; private set; }

    public int ExitCode { get; private set; }

    public int ProcessId { get; private set; }

    public BedrockGame(string sAuthJson)
    {
        string sAuth;
        try
        {
            sAuth = JsonNode.Parse(sAuthJson)?["sauth_json"]?.ToString() ?? string.Empty;
        }
        catch
        {
            throw new JsonException("Cookies 不合法");
        }
        Authenticator = new BedrockAuthenticator(sAuth);
        var bedrockPath = BedrockGamePath.GetBedrockPath();
        if (bedrockPath == null)
        {
            throw new FileNotFoundException("请先前往网易发烧游戏下载我的世界高清模拟器");
        }
        Path = bedrockPath;
    }

    public async Task LaunchAsync()
    {
        Logger.Debug("Launcher Path: {Path}", Path.Launcher);
        Process[] processesByName = System.Diagnostics.Process.GetProcessesByName(System.IO.Path.GetFileNameWithoutExtension(Path.Launcher));
        foreach (Process process in processesByName)
        {
            if (process.MainModule?.FileName == Path.Launcher)
            {
                process.Kill();
            }
        }
        await File.WriteAllBytesAsync(Path.NeteaseData, NeteaseData.Mc163Data);
        var availablePort = NetHelper.GetAvailablePort();
        Authenticator.StartListening(availablePort);
        WindowsHelper.ProcessInformation processInformation = WindowsHelper.CreateSuspendedProcess(Path.Launcher, $"port=\"{availablePort}\"");
        ProcessId = processInformation.ProcessId;
        Process = System.Diagnostics.Process.GetProcessById(processInformation.ProcessId);
        Process.EnableRaisingEvents = true;
        Process.Exited += OnGameExit;
        WindowsHelper.InjectRemoteThread(processInformation.ProcessHandle, System.IO.Path.Combine(AppContext.BaseDirectory, "resources", "game", "api-ms-win-crt-utility-l1-1-1.dll"));
        WindowsHelper.ResumeThread(processInformation.ThreadHandle);
    }

    private void OnGameExit(object? sender, object e)
    {
        Complete = true;
        HasExited = true;
        if (Process != null)
        {
            ExitCode = Process.ExitCode;
            Process.Exited -= OnGameExit;
            Process.Dispose();
        }
    }

    public override void Dispose()
    {
        if (!HasExited)
        {
            try
            {
                Process?.Kill();
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Failed to kill process");
            }
        }
        try
        {
            Process?.Dispose();
        }
        catch (Exception exception2)
        {
            Logger.Error(exception2, "Failed to dispose process");
        }
        try
        {
            Authenticator?.Dispose();
        }
        catch (Exception exception3)
        {
            Logger.Error(exception3, "Failed to dispose authentication service");
        }
        GC.SuppressFinalize(this);
    }
}
