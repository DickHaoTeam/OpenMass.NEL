using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Mobile;
using Mass.Application.Models;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities;
using Mass.Domain.Entities;
using Mass.Domain.ValueObjects;
using Mass.Game.Launcher.Enums;
using Mass.Game.Launcher.Helpers;
using Mass.Game.Launcher.Paths;
using Mass.Game.Launcher.Values;
using Serilog;

namespace Mass.Game.Launcher.Cpp;

public class CppGame(EntityLaunchCppGame args) : GameInstance
{
    private CancellationTokenSource? _tokenSource;

    public readonly string GameId = args.GameId;

    public readonly string Name = args.Name;

    public readonly MobileSession Session = args.Session;

    private static readonly int TotalStep = Enum.GetValues(typeof(CppStep)).Length;

    private FileSystemWatcher? Watcher { get; set; }

    private static ILogger Logger { get; } = Log.Logger.Category("BedrockGame");

    public EntityProgress Progress { get; set; } = new EntityProgress(EnumStepPhase.Wait, 0, 0, 0, "正在启动中");

    public bool Starting { get; set; }

    public EnumStepPhase LastPhase { get; set; }

    public CppStep LastStep { get; set; }

    private static CppTask Task { get; } = new();

    public bool Launched { get; private set; }

    private Process? Process { get; set; }

    private CppGamePath Path { get; set; } = new CppGamePath(args);

    private CppGameValue Value { get; } = CppGameValue.Get(args.Value);

    public bool HasExited { get; private set; }

    public int ExitCode { get; private set; }

    public int ProcessId { get; private set; }

    private CppGameRpc? Rpc { get; set; }

    private CppGameAuthenticator? Authenticator { get; set; }

    public event Action<CppGame>? GameProgressChanged;

    public event Action? Disposed;

    private async Task LaunchStepsAsync()
    {
        _tokenSource = new CancellationTokenSource();
        await Task.CallPrepareGame(this, _tokenSource.Token);
        await StartGameAsync(_tokenSource.Token);
        Patch();
    }

    public override void Dispose()
    {
        try
        {
            _tokenSource?.Cancel();
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to cancel tasks");
        }
        if (!HasExited)
        {
            try
            {
                Process?.Kill();
            }
            catch (Exception exception2)
            {
                Logger.Error(exception2, "Failed to kill process");
            }
        }
        try
        {
            Process?.Dispose();
        }
        catch (Exception exception3)
        {
            Logger.Error(exception3, "Failed to dispose process");
        }
        try
        {
            Rpc?.Dispose();
        }
        catch (Exception exception4)
        {
            Logger.Error(exception4, "Failed to dispose rpc service");
        }
        Rpc = null;
        try
        {
            Authenticator?.Dispose();
        }
        catch (Exception exception5)
        {
            Logger.Error(exception5, "Failed to dispose authentication service");
        }
        Authenticator = null;
        try
        {
            Disposed?.Invoke();
        }
        catch (Exception exception6)
        {
            Logger.Error(exception6, "Failed to invoke dispose event");
        }
        Disposed = null;
        GC.SuppressFinalize(this);
    }

    private void OnGameExit(object? sender, EventArgs e)
    {
        Complete = true;
        HasExited = true;
        ReportProgress(EnumStepPhase.Complete, CppStep.GameProcess, 0, $"进程 {ProcessId} 已退出");
        if (Process != null)
        {
            ExitCode = Process.ExitCode;
            Process.Exited -= OnGameExit;
            Process.Dispose();
        }
    }

    private void Patch()
    {
        if (args.GameId != "4638866978460665031")
        {
            return;
        }
        string found;
        while (!string.IsNullOrEmpty(found = DirectoryHelper.Search(Path.BePackCache, "HudAddonScript.mcp")))
        {
            Logger.Debug("Find mcp path '{Path}'", found);
            DirectoryHelper.Delete(System.IO.Path.GetDirectoryName(found)!);
        }
        DirectoryHelper.Create(Path.BePackCache);
        Watcher = new FileSystemWatcher
        {
            Path = Path.BePackCache,
            Filter = "HudAddonScript.mcp",
            IncludeSubdirectories = true,
            EnableRaisingEvents = true
        };
        Watcher.Created += OnFileCreate;
    }

    private void OnFileCreate(object sender, FileSystemEventArgs e)
    {
        Logger.Debug("Monitor mcp path '{Path}'", e.FullPath);
        FileHelper.Copy(Path.PatchMcpSource, System.IO.Path.Combine(System.IO.Path.GetDirectoryName(e.FullPath)!, System.IO.Path.GetFileName(Path.PatchMcpSource)));
    }

    public async Task PrepareGameAsync(CancellationToken cancellationToken)
    {
        ReportProgress(EnumStepPhase.Download, CppStep.Game, 0);
        EntityCppGameClientInfo info = await Session.GetCppGameClientInfo();
        if (FileHelper.ReadAllText(Path.BedrockHash) != info.Md5)
        {
            DirectoryHelper.Delete(Path.BedrockLauncher);
            await DownloadHelper.DownloadAsync(info.Url, Path.GameZip, (int p) =>
            {
                ReportProgress(EnumStepPhase.Download, CppStep.Game, p);
            }, Value.MaxConcurrency, cancellationToken);
            await CompressionHelper.ExtractAsync(Path.GameZip, Path.Bedrock, (int p) =>
            {
                ReportProgress(EnumStepPhase.Install, CppStep.Game, p);
            }, cancellationToken);
            FileHelper.Delete(Path.GameZip);
            await FileHelper.WriteAllTextAsync(Path.BedrockHash, info.Md5);
        }
    }

    public void StartLaunch()
    {
        System.Threading.Tasks.Task.Run(LaunchAsync);
    }

    private async Task LaunchAsync()
    {
        Starting = true;
        try
        {
            await LaunchStepsAsync();
        }
        catch (TaskCanceledException)
        {
            Logger.Warning("Launch game task cancelled.");
            Failed = true;
            Complete = true;
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to launch game");
            ReportProgress(EnumStepPhase.Error, LastStep, 0, "启动失败于 " + GetStepName(LastPhase, LastStep) + ": " + exception.Message);
            Failed = true;
        }
        finally
        {
            Starting = false;
        }
    }

    private void ReportProgress(EnumStepPhase phase, CppStep step, int percentage, string message = "")
    {
        Progress = new EntityProgress(phase, (int)step, TotalStep, percentage, GetStepMessage(phase, step, message));
        ReportProgress();
        LastPhase = phase;
        LastStep = step;
    }

    private string GetStepMessage(EnumStepPhase phase, CppStep step, string message = "")
    {
        if (phase != EnumStepPhase.Error && phase != EnumStepPhase.Complete)
        {
            return "正在" + GetStepName(phase, step);
        }
        return message;
    }

    private string GetStepName(EnumStepPhase phase, CppStep step)
    {
        if (phase == EnumStepPhase.Download && step == CppStep.Game)
        {
            return "下载游戏";
        }
        if (phase == EnumStepPhase.Install && step == CppStep.Game)
        {
            return "安装游戏";
        }
        if (step == CppStep.GameProcess)
        {
            return "启动游戏";
        }
        return "处理启动阶段";
    }

    public void ReportProgress()
    {
        GameProgressChanged?.Invoke(this);
    }

    private async Task StartGameAsync(CancellationToken token)
    {
        try
        {
            await StartGameUnsafe(token);
        }
        catch (Exception ex) when (ex is SocketException || ex is HttpListenerException { ErrorCode: 32 })
        {
            Logger.Warning("Concurrent game start detected. Another launch is in progress, retrying in 1 second.");
            await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(1.0), token);
            Logger.Warning("Retrying start game.");
            await StartGameUnsafe(token);
        }
    }

    private async Task StartGameUnsafe(CancellationToken token)
    {
        var percentage = 0;
        token.ThrowIfCancellationRequested();
        Report();
        var rpcPort = NetHelper.GetAvailablePort();
        Rpc = new CppGameRpc(args.Session, args.GameType, args.ServerAddress, args.ServerPort, args.Name);
        Rpc.StartListen(rpcPort);
        token.ThrowIfCancellationRequested();
        var authenticatorPort = NetHelper.GetAvailablePort();
        Authenticator = new CppGameAuthenticator(args.Session, args.GameId, args.GameType);
        Authenticator.StartListen(authenticatorPort);
        Report();
        token.ThrowIfCancellationRequested();
        var skinPath = System.IO.Path.GetFullPath(PathHelper.Combine(AssemblyHelper.Directory, Value.SkinPath));
        var skinMd5 = (await File.ReadAllBytesAsync(skinPath, token)).Md5Hex(upperCase: false);
        var content = JsonHelper.SerializeIndented(new CppGameConfig(rpcPort, $"http://127.0.0.1:{authenticatorPort}", Path.ConfigFile, skinMd5, skinPath, args.GameId, "Mass", args.ServerAddress, args.ServerPort, uint.Parse(args.Session.UserId), args.Session.Md5Token, args.Name));
        await FileHelper.WriteAllTextAsync(Path.ConfigFile, content);
        token.ThrowIfCancellationRequested();
        Process = new Process
        {
            StartInfo = new ProcessStartInfo(Path.BedrockLauncherFile, "errorlog=\"" + Path.ErrorLog + "\"")
            {
                UseShellExecute = false,
                WorkingDirectory = Path.BedrockLauncher,
                CreateNoWindow = true
            },
            EnableRaisingEvents = true
        };
        Process.Exited += OnGameExit;
        Process.Start();
        ProcessId = Process.Id;
        Launched = true;
        ReportProgress(EnumStepPhase.Complete, CppStep.GameProcess, 0, $"进程 {ProcessId} 已启动");

        void Report()
        {
            ReportProgress(EnumStepPhase.Wait, CppStep.GameProcess, percentage);
            percentage += 50;
        }
    }

    public override string ToString()
 => Progress.ToString();
}
