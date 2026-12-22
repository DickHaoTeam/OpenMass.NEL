using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Event;
using Mass.Application.Helpers;
using Mass.Application.Managers;
using Mass.Application.Models;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Entities;
using Mass.Domain.ValueObjects;
using Mass.Game.Launcher;
using Mass.Game.Launcher.Entities.Java;
using Mass.Game.Launcher.Helpers;
using Mass.Game.Launcher.Java;
using Mass.Game.Launcher.Java.Option;
using Mass.Game.Proxy;
using Matrix.Core.Events;
using Matrix.Core.Helper;
using Matrix.Core.Native;
using Serilog;

namespace Matrix.Core.Java;

public class ShadowJavaGame(EntityLaunchFakeJavaGame args) : GameInstance
{
    private static int _serialCounter;

    private static int _headlessSerialCounter;

    private static readonly int TotalStep = Enum.GetValues(typeof(ShadowJavaStep)).Length;

    private readonly object _logLock = new();
    private readonly Queue<string> _recentLog = new();

    private bool _crashDetectedByLog;

    private CancellationTokenSource? _tokenSource;

    public static ILogger Logger { get; } = Serilog.Log.Logger.Category("JavaGame");

    private static ShadowJavaTask Task { get; } = new();

    public string Name { get; } = args.Name;

    public ObservableCollection<string> BanNames { get; } = [];

    public string GameId { get; } = args.GameId;

    public string ServerAddress { get; } = args.ServerAddress;

    public int ServerPort { get; } = args.ServerPort;

    public EnumGameVersion Version { get; } = args.GameVersion;

    public EnumGameType Type { get; } = args.GameType;

    public bool PacketRedirect { get; } = args.Type == ShadowJavaGameType.EchoClientV2;

    public bool PacketRedirectOld { get; } = args.Type == ShadowJavaGameType.EchoClient;

    public bool Headless { get; } = args.Type == ShadowJavaGameType.EnderClient;

    public bool Ghost { get; } = args.Type == ShadowJavaGameType.ShadowClientV2;

    public ShadowJavaGameType ClientType { get; } = args.Type;

    public bool HwidSpoof { get; } = args.HwidSpoof;

    private ShadowJavaGamePath Path { get; } = new(args.GameVersion, args.RootPath);

    public HeypixelController? HeypixelController { get; set; }

    private JavaLog Log { get; } = new(args.GameVersion);

    public NativeConnection? NativeConnection { get; set; }

    public DesktopSession Session { get; } = args.Session;

    public string MachineCode { get; } = HashHelper.GetIdentifier(args.Session.UserId);

    public string SerialNumber { get; } =
        $"{(args.Type != ShadowJavaGameType.EnderClient ? "S" : "E")}-{(args.Type != ShadowJavaGameType.EnderClient ? Interlocked.Increment(ref _serialCounter) : Interlocked.Increment(ref _headlessSerialCounter)):D3}";

    public EntityProgress Progress { get; set; } = new(EnumStepPhase.Wait, 0, 0, 0, "正在启动中");

    public EnumStepPhase LastPhase { get; set; }

    public ShadowJavaStep LastStep { get; set; }

    public ShadowJavaRpc? Rpc { get; set; }

    public GameProxy? Proxy { get; set; }

    private Authenticator? Authenticator { get; set; }

    private JavaGameOption? GameOptions { get; set; }

    private Process? Process { get; set; }

    public int ProcessId { get; private set; }

    public bool HasExited { get; private set; }

    public int ExitCode { get; private set; }

    public string WPFLauncherPath { get; set; } = string.Empty;

    public List<ShadowComponentPath>? Components { get; set; }

    public string ModHashList { get; set; } = string.Empty;

    public string JavaPath { get; set; } = string.Empty;

    public ShadowServerModPath? ServerModPath { get; set; }

    public event Action<ShadowJavaGame>? GameProgressChanged;

    public event Action<ShadowJavaGame>? GameStarted;

    public event Action<ShadowJavaGamePath>? GameStarting;

    public void StartLaunch() => _ = StartLaunchAsync();

    public Task StartLaunchAsync()
        => System.Threading.Tasks.Task.Run(() => LaunchAsync());

    internal void MountNativeConnection(NativeConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        NativeConnection?.GhostClientInstalled -= OnGhostClientInstalled;
        NativeConnection = connection;
        connection.GhostClientInstalled += OnGhostClientInstalled;
    }

    internal void DisposeNativeConnection()
    {
        var nativeConnection = NativeConnection;
        NativeConnection = null;
        if (nativeConnection != null)
        {
            nativeConnection.GhostClientInstalled -= OnGhostClientInstalled;
            nativeConnection.Dispose();
        }
    }

    private void OnGhostClientInstalled(NativeConnection connection)
    {
        if (connection == NativeConnection)
        {
            ReportProgress(EnumStepPhase.Complete, ShadowJavaStep.GameWindow, 0, $"进程 {ProcessId} 已挂载");
            EventBus.Instance.CallBack(new EventGameMounted(this));
        }
    }

    private void LaunchPreCheck()
    {
        if (Directory.GetCurrentDirectory().Contains(' ')) throw new ArgumentException("程序路径中包含空格");
    }

    private async Task LaunchAsync()
    {
        try
        {
            LaunchPreCheck();
            await LaunchStepsAsync();
        }
        catch (TaskCanceledException)
        {
            Logger.Warning("Launch game task cancelled.");
            Failed = true;
            Complete = true;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Failed to launch game");
            ReportProgress(EnumStepPhase.Error, LastStep, 0,
                "启动失败于 " + GetStepName(LastPhase, LastStep) + ": " + ex.Message);
            Failed = true;
        }
    }

    private async Task LaunchStepsAsync()
    {
        _tokenSource = new CancellationTokenSource();
        await Task.CallPrepareAuthDll(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareJre(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareBaseVersion(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareVersion(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareComponents(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        InstallComponents();
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareServerResource(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        InstallServerResources();
        _tokenSource.Token.ThrowIfCancellationRequested();
        if (!GameInstanceManager.GetAll().Where(g => g != this)
                .Any(g => g is ShadowJavaGame { HasExited: false } && !g.Failed && !g.Complete)) PrepareStart();
        _tokenSource.Token.ThrowIfCancellationRequested();
        await StartGameAsync(_tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        if (!Headless) WaitWindow();
    }

    public async Task StartProxy(int port)
    {
        if (Proxy == null)
        {
            Proxy = new GameProxy(new EntityLaunchGameProxy(Session, "protocol-heypixel-redirect", EnumGameType.NetGame,
                EnumGameVersion.V_1_20, "", args.Name, "127.0.0.1", port)
            {
                Value = args.ProxyValue
            })
            {
                DisplayAddress = "pc.bjdmc.net"
            };
            await Proxy.ListenAsync(NetHelper.GetAvailablePort(25565));
            ReportProgress(EnumStepPhase.Complete, ShadowJavaStep.GameWindow, 0, $"您可以使用 127.0.0.1:{port} 进入服务器了");
            EventBus.Instance.CallBack(new EventGameMounted(this));
        }
    }

    private void PrepareEnvironment()
    {
        try
        {
            FileHelper.WriteAllText(Path.Minecraft.ModSettings, JsonHelper.SerializeIndented(new EntityModSettings
            {
                GamePopup = true,
                NetworkEncrypt = Type != EnumGameType.LanGame,
                NetworkCompressionThreshold = -100
            }));
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Error while prepare mod settings.");
        }

        try
        {
            FileHelper.WriteAllText(Path.Minecraft.WordV, "0");
        }
        catch (Exception exception2)
        {
            Logger.Warning(exception2, "Error while prepare word v.");
        }

        try
        {
            DirectoryHelper.Copy(System.IO.Path.Combine("data", "cache", "authentication"), Path.Minecraft.Runtime);
            DirectoryHelper.Copy(System.IO.Path.Combine("data", "cache", "authentication"), Path.JavaBin);
        }
        catch (Exception exception3)
        {
            Logger.Warning(exception3, "Error while prepare authentication component.");
        }
    }

    private void PrepareStart()
    {
        PrepareEnvironment();
        PrepareOptions();
    }

    private void PrepareOptions()
    {
        try
        {
            GameOptions = JavaGameOption.Open(Version, Path.Minecraft.Options);
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Failed to load game options.");
        }

        if (GameOptions == null) return;
        try
        {
            var text = "zh_" + (Version <= EnumGameVersion.V_1_10_2 ? "CN" : "cn");
            Logger.Information("Setting game language to {Language}.", text);
            GameOptions.Language = text;
        }
        catch (Exception exception2)
        {
            Logger.Warning(exception2, "Failed to set game language.");
        }

        if (!GameOptions.HasKey(GameOptions.Key.Narrator))
            try
            {
                Logger.Information("Setting game narrator to {Narrator}.", JavaNarrator.Off);
                GameOptions.Narrator = JavaNarrator.Off;
            }
            catch (Exception exception3)
            {
                Logger.Warning(exception3, "Failed to set game narrator.");
            }

        if (GameOptions.HasKey(GameOptions.Key.OnboardAccessibility)) return;
        try
        {
            Logger.Information("Setting game onboard accessibility to {OnboardAccessibility}.", true);
            GameOptions.OnboardAccessibility = true;
        }
        catch (Exception exception4)
        {
            Logger.Warning(exception4, "Failed to set game onboard accessibility.");
        }
    }

    private async Task StartGameAsync(CancellationToken token)
    {
        var retry = false;
        try
        {
            await StartGameUnsafe(token);
        }
        catch (SocketException)
        {
            retry = true;
        }

        if (retry)
        {
            Logger.Warning("Concurrent game start detected. Another launch is in progress, retrying in 1 second.");
            await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(1.0), token);
            Logger.Warning("Retrying start game.");
            await StartGameUnsafe(token);
        }
    }

    private async Task StartGameUnsafe(CancellationToken token)
    {
        ReportProgress(EnumStepPhase.Wait, ShadowJavaStep.GameProcess, 40);
        var availablePort = NetHelper.GetAvailablePort();
        Rpc = new ShadowJavaRpc(this)
        {
            NeedCha = true
        };
        Rpc.StartListen(availablePort);
        var availablePort2 = NetHelper.GetAvailablePort();
        Authenticator = new ShadowJavaGameAuthenticator(this);
        Authenticator.StartListening(availablePort2);
        GameStarting?.Invoke(Path);
        var arguments = JavaCommand.Build(Session, Path.Minecraft, Path.Minecraft, Type, Version, availablePort2,
            availablePort, GameId, "pc.bjdmc.net", 25565, Name, 4096, args.Type != ShadowJavaGameType.EchoClientV2);
        Process = await StubHelper.StartAsync(Headless ? Path.HeadlessJavaExe : Path.JavaExe, Path.Minecraft.Root,
            arguments, OnDataReceived, OnDataReceived);
        _ = GameExitMonitor(Process);
        ProcessId = Process.Id;
        if (!Headless && args.Type != ShadowJavaGameType.None)
            try
            {
                var connection = await NativeInjection.Inject(SerialNumber, MachineCode, WPFLauncherPath, JavaPath,
                    Session.UserId, ProcessId, Environment.ProcessId, PacketRedirect, PacketRedirectOld, Ghost,
                    HwidSpoof);
                MountNativeConnection(connection);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Failed to inject native");
                if (Process != null) WindowsHelper.KillProcess(Process.Id, 23333u);
            }

        GameStarted?.Invoke(this);
        ReportProgress(EnumStepPhase.Wait, ShadowJavaStep.GameProcess, 50);
    }

    private async Task GameExitMonitor(Process process)
    {
        await process.WaitForExitAsync();
        Complete = true;
        HasExited = true;
        ExitCode = process.ExitCode;
        Logger.Debug("Game {Pid} exit with code {Code}.", ProcessId, ExitCode);
        if (_crashDetectedByLog || ExitCode != 0)
        {
            ReportProgress(EnumStepPhase.Error, ShadowJavaStep.GameProcess, 0, "游戏已崩溃，分析错误原因中");
            Logger.Information("Game crash detected try analyze reason.");
            try
            {
                string[] recentLog;
                lock (_logLock)
                {
                    recentLog = [.. _recentLog];
                }

                var text = JavaCrashAnalyzer.Analyze(Path.Minecraft, recentLog, ExitCode);
                Logger.Information("Analyze game crash reason: {Reason}.", text);
                ReportProgress(EnumStepPhase.Error, ShadowJavaStep.GameProcess, 0, text);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Failed to analyze crash");
                ReportProgress(EnumStepPhase.Error, ShadowJavaStep.GameWindow, 0, "游戏发生了崩溃，崩溃分析失败。");
            }
        }
        else
        {
            ReportProgress(EnumStepPhase.Complete, ShadowJavaStep.GameProcess, 0, $"进程 {ProcessId} 已退出");
        }

        try
        {
            DisposeNativeConnection();
        }
        catch (Exception exception2)
        {
            Logger.Error(exception2, "Failed to close native connection");
        }

        try
        {
            Proxy?.Dispose();
        }
        catch (Exception exception3)
        {
            Logger.Error(exception3, "Failed to close proxy");
        }

        Proxy = null;
    }

    private void OnDataReceived(object sender, DataReceivedEventArgs e)
    {
        try
        {
            var data = e.Data;
            if (data == null) return;
            lock (_logLock)
            {
                _recentLog.Enqueue(data);
                if (_recentLog.Count > 500) _recentLog.Dequeue();
                if (!_crashDetectedByLog && (data.Contains("Crash report saved to") ||
                                             data.Contains("This crash report has been saved to:") ||
                                             data.Contains(
                                                 "An exception was thrown, the game will display an error screen and halt.")))
                    _crashDetectedByLog = true;
            }

            if (!string.IsNullOrWhiteSpace(data))
            {
                if (data.Contains(Log.Disconnect))
                {
                    Thread.Sleep(1000);
                    Rpc?.SendReconnect();
                }

                if (data.StartsWith("[ERROR] "))
                {
                    var s = data.Substring("[ERROR] ".Length);
                    var propertyValue = Encoding.UTF8.GetString(Convert.FromBase64String(s));
                    Logger.Error("Error from loader {Error}", propertyValue);
                }
            }
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Error while sending game reconnect request.");
        }
    }

    private void WaitWindow()
    {
        if (Process != null)
        {
            ReportProgress(EnumStepPhase.Wait, ShadowJavaStep.GameWindow, 99);
            Process.WaitForInputIdle();
            ReportProgress(EnumStepPhase.Complete, ShadowJavaStep.GameWindow, 0, $"进程 {ProcessId} 已启动");
        }
    }

    private string GetStepMessage(EnumStepPhase phase, ShadowJavaStep step, string message = "")
    {
        if (phase == EnumStepPhase.Error || phase == EnumStepPhase.Complete) return message;
        return "正在" + GetStepName(phase, step);
    }

    public void ReportProgress(EnumStepPhase phase, ShadowJavaStep step, int percentage, string message = "")
    {
        Progress = new EntityProgress(phase, (int)step, TotalStep, percentage, GetStepMessage(phase, step, message));
        ReportProgress();
        LastPhase = phase;
        LastStep = step;
    }

    private string GetStepName(EnumStepPhase phase, ShadowJavaStep step)
    {
        if (phase == EnumStepPhase.Download)
            return step switch
            {
                ShadowJavaStep.AuthDll => "下载验证支持库",
                ShadowJavaStep.GameWindow => $"等待游戏窗口 Pid: {ProcessId}",
                ShadowJavaStep.CoreLib => "下载核心支持库",
                ShadowJavaStep.BaseVersion => "下载底包",
                ShadowJavaStep.GameVersion => "下载游戏版本",
                ShadowJavaStep.Java => "下载Java",
                ShadowJavaStep.GameProcess => "启动游戏",
                ShadowJavaStep.Components => "下载核心组件",
                ShadowJavaStep.ServerResource => "下载服务器模组",
                _ => "处理启动阶段"
            };
        if (phase == EnumStepPhase.Install)
            switch (step)
            {
                case ShadowJavaStep.Components:
                    return "安装核心组件";
                case ShadowJavaStep.CoreLib:
                    return "安装核心支持库";
                case ShadowJavaStep.ServerResource:
                    return "安装服务器模组";
                case ShadowJavaStep.BaseVersion:
                    return "安装底包";
                case ShadowJavaStep.Java:
                    return "安装Java";
                case ShadowJavaStep.GameVersion:
                    return "安装游戏版本";
                case ShadowJavaStep.AuthDll:
                    return "安装验证支持库";
            }

        return step switch
        {
            ShadowJavaStep.GameProcess => "启动游戏",
            ShadowJavaStep.GameWindow => $"等待游戏窗口 Pid: {ProcessId}",
            _ => "处理启动阶段"
        };
    }

    public void ReportProgress() => GameProgressChanged?.Invoke(this);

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
            try
            {
                Process?.Kill();
            }
            catch (Exception exception2)
            {
                Logger.Error(exception2, "Failed to kill game process");
            }

        try
        {
            Process?.Dispose();
        }
        catch (Exception exception3)
        {
            Logger.Error(exception3, "Failed to dispose game process");
        }

        Process = null;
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
            DisposeNativeConnection();
        }
        catch (Exception exception6)
        {
            Logger.Error(exception6, "Failed to dispose native connection");
        }

        try
        {
            Proxy?.Dispose();
        }
        catch (Exception exception7)
        {
            Logger.Error(exception7, "Failed to close proxy");
        }

        Proxy = null;
        GC.SuppressFinalize(this);
    }

    public override string ToString()
    {
        if (Proxy != null && !Complete) return $"127.0.0.1:{Proxy.ProxyPort}";
        return Progress.ToString();
    }

    public async Task PrepareAuthDllAsync(CancellationToken cancellationToken)
    {
        var authenticationPath = System.IO.Path.Combine("data", "cache", "authentication");
        var neteasePatchList = NeteaseDesktop.Instance.NeteasePatchList;
        var last = neteasePatchList.Last();
        WPFLauncherPath =
            System.IO.Path.GetFullPath(System.IO.Path.Combine("data", "cache", "patch", last.Key, "WPFLauncher.exe"));
        var authenticationVersionPath = System.IO.Path.Combine("data", "cache", "authentication.dat");
        try
        {
            if (FileHelper.ReadAllText(authenticationVersionPath) == last.Key) return;
            DirectoryHelper.Delete(authenticationPath);
            var value = neteasePatchList.Last(kvp => kvp.Value.Url.Contains(".exe"));
            KeyValuePair<string, EntityJavaPatch>? keyValuePair = neteasePatchList.Last();
            if (keyValuePair.Value.Key == value.Key) keyValuePair = null;
            KeyValuePair<string, EntityJavaPatch>?[] patches = [value, keyValuePair];
            foreach (var patch in patches)
                if (patch.HasValue)
                    DirectoryHelper.Copy(
                        System.IO.Path.Combine(await DownloadVersion(patch.Value, cancellationToken), "authentication",
                            "x64"), authenticationPath);
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Unable prepare auth dll");
            var installLocation = OperatingSystem.IsWindows() ? NeteaseHelper.GetInstallLocation(false) : string.Empty;
            var installLocation2 = OperatingSystem.IsWindows() ? NeteaseHelper.GetInstallLocation(true) : string.Empty;
            var sourceRoot = Directory.Exists(installLocation) ? installLocation :
                Directory.Exists(installLocation2) ? installLocation2 : string.Empty;
            if (string.IsNullOrEmpty(sourceRoot)) throw new Exception("请安装网易我的世界盒子");
            DirectoryHelper.Copy(System.IO.Path.Combine(sourceRoot, "authentication", "x64"), authenticationPath);
        }

        await FileHelper.WriteAllTextAsync(authenticationVersionPath, last.Key);
    }

    private async Task<string> DownloadVersion(KeyValuePair<string, EntityJavaPatch> patch,
        CancellationToken cancellationToken)
    {
        var zipPath = System.IO.Path.Combine("data", "temp", System.IO.Path.GetFileName(patch.Value.Url));
        var versionPath = System.IO.Path.Combine("data", "cache", "patch", patch.Key);
        var md5Path = System.IO.Path.Combine(versionPath, "version.md5");
        if (FileHelper.ReadAllText(md5Path) == patch.Value.Md5) return versionPath;
        await DownloadHelper.DownloadAsync(patch.Value.Url, zipPath,
            p => { ReportProgress(EnumStepPhase.Download, ShadowJavaStep.AuthDll, p); }, 4, cancellationToken);
        await CompressionHelper.ExtractAsync(zipPath, versionPath,
            p => { ReportProgress(EnumStepPhase.Install, ShadowJavaStep.AuthDll, p); }, cancellationToken);
        FileHelper.Delete(zipPath);
        if (patch.Value.Url.Contains(".exe"))
        {
            var exePath = Directory.EnumerateFiles(versionPath, "*.exe", SearchOption.TopDirectoryOnly).First();
            var tempPath = System.IO.Path.Combine("data", "temp", System.IO.Path.GetFileName(exePath));
            await InnoHelper.Unpack(exePath, tempPath,
                p => { ReportProgress(EnumStepPhase.Install, ShadowJavaStep.AuthDll, p); }, cancellationToken);
            DirectoryHelper.Copy(System.IO.Path.Combine(tempPath, "{app}"), versionPath);
            DirectoryHelper.Delete(tempPath);
            File.Delete(exePath);
        }

        await FileHelper.WriteAllTextAsync(md5Path, patch.Value.Md5);
        return versionPath;
    }

    public async Task PrepareComponentsAsync(CancellationToken cancellationToken)
    {
        var itemIdList = (await Session.GetAuthItemsAsync(Type, Version)).ItemIdList;
        var array = await Session.GetItemDownloadAsync(itemIdList);
        ModHashList = JsonHelper.Serialize(Session.GetModHashList(array));
        List<ShadowComponentPath> downloads = [];
        Components = [];
        var array2 = array;
        foreach (var entityItemDownload in array2)
        {
            var entitySubItemDownload = entityItemDownload.SubEntities.FirstOrDefault(s => s.GameVersion == Version);
            if (entitySubItemDownload != null)
            {
                var shadowComponentPath = new ShadowComponentPath(Path, entityItemDownload, entitySubItemDownload);
                Components.Add(shadowComponentPath);
                if (File.Exists(shadowComponentPath.ComponentSource))
                {
                    if ((FileHelper.ReadAllText(shadowComponentPath.ComponentMd5) ?? string.Empty).Contains(
                            entitySubItemDownload.ResourceMd5)) continue;
                    Logger.Warning(
                        "MD5 checksum mismatch detected for '{Path}'. Expected: {ExpectedMd5}. Re-downloading.",
                        shadowComponentPath.ComponentMd5, entitySubItemDownload.ResourceMd5);
                    DirectoryHelper.Delete(shadowComponentPath.ComponentDic);
                }

                DirectoryHelper.Delete(shadowComponentPath.ComponentCache);
                downloads.Add(shadowComponentPath);
            }
            else
            {
                Logger.Warning("Cannot found a component in {Json}", JsonHelper.Serialize(entityItemDownload));
            }
        }

        if (downloads.Count == 0) return;
        ReportProgress(EnumStepPhase.Download, ShadowJavaStep.Components, 0);
        await DownloadHelper.DownloadAllAsync([.. downloads.Select(p => (p.Item.ResourceUrl, ModZip: p.ComponentZip))],
            p => { ReportProgress(EnumStepPhase.Download, ShadowJavaStep.Components, p); }, 4, cancellationToken);
        await CompressionHelper.ExtractAllAsync(
            [.. downloads.Select(p => (ModZip: p.ComponentZip, ModCache: p.ComponentCache))],
            p => { ReportProgress(EnumStepPhase.Install, ShadowJavaStep.Components, p); }, cancellationToken);
        foreach (var path in downloads)
        {
            FileHelper.Delete(path.ComponentZip);
            string[] array3 = [.. Directory.EnumerateFiles(path.ComponentCache, "*.jar", SearchOption.AllDirectories)];
            if (array3.Length != 0)
            {
                var text = array3.First();
                if (array3.Length > 1)
                    Logger.Warning(
                        "Multiple Component files were found in {Path}. Only the first one will be processed: {ModPath}.",
                        path.ComponentCache, text);
                Logger.Debug("Copying component file from {Source} to {Target}.", text, path.ComponentSource);
                FileHelper.Copy(text, path.ComponentSource);
                Logger.Debug("Writing MD5 checksum '{Md5}' to '{Path}'", path.ComponentMd5, path.Item.ResourceMd5);
                await FileHelper.WriteAllTextAsync(path.ComponentMd5, JsonHelper.Serialize(new Dictionary<long, string>
                {
                    {
                        (long)Version,
                        path.Item.ResourceMd5
                    }
                }));
                await FileHelper.WriteAllTextAsync(path.ComponentFlag, "true");
                DirectoryHelper.Delete(path.ComponentCache);
            }
            else
            {
                Logger.Warning("No component files were found in {Path}. The launch process may fail.",
                    path.ComponentCache);
                DirectoryHelper.Delete(path.ComponentCache);
            }
        }
    }

    private void InstallComponents()
    {
        if (Components == null) throw new ArgumentNullException("Components");
        if (GameInstanceManager.GetAll().Where(g => g != this).Any(g =>
                g is ShadowJavaGame { HasExited: false } shadowJavaGame && !g.Failed && !g.Complete &&
                shadowJavaGame.Headless)) return;
        try
        {
            DirectoryHelper.Delete(Path.Minecraft.Mods);
            foreach (var component in Components)
                FileHelper.Copy(component.ComponentSource,
                    System.IO.Path.Combine(Path.Minecraft.Root, component.Target));
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Error while prepare components.");
        }
    }

    public async Task PrepareJreAsync(CancellationToken cancellationToken)
    {
        JavaPath = Path.JavaExe;
        if (!File.Exists(Path.JavaExe))
        {
            ReportProgress(EnumStepPhase.Download, ShadowJavaStep.Java, 0);
            await DownloadHelper.DownloadAsync(Path.JavaUrl, Path.JavaZip,
                p => { ReportProgress(EnumStepPhase.Download, ShadowJavaStep.Java, p); }, 4, cancellationToken);
            await CompressionHelper.ExtractAsync(Path.JavaZip, Path.Java,
                p => { ReportProgress(EnumStepPhase.Install, ShadowJavaStep.Java, p); }, cancellationToken);
            FileHelper.Delete(Path.JavaZip);
        }
    }

    public async Task PrepareServerResourceAsync(CancellationToken cancellationToken)
    {
        var entityItemDownload = await Session.GetItemDownloadAsync(Convert.ToUInt64(GameId));
        var subItem = entityItemDownload.SubEntities.First();
        ServerModPath = new ShadowServerModPath(Version, Path.GameCache, entityItemDownload, subItem);
        if (!(FileHelper.ReadAllText(ServerModPath.ResourceMd5) ?? string.Empty).Contains(subItem.ResourceMd5))
        {
            DirectoryHelper.Delete(ServerModPath.Resource);
            ReportProgress(EnumStepPhase.Download, ShadowJavaStep.ServerResource, 0);
            var zipPath = System.IO.Path.Combine(Path.Temp, subItem.ResourceName);
            await DownloadHelper.DownloadAsync(subItem.ResourceUrl, zipPath,
                p => { ReportProgress(EnumStepPhase.Download, ShadowJavaStep.ServerResource, p); }, 4,
                cancellationToken);
            await CompressionHelper.ExtractAsync(zipPath, ServerModPath.Resource,
                p => { ReportProgress(EnumStepPhase.Install, ShadowJavaStep.ServerResource, p); }, cancellationToken);
            FileHelper.Delete(zipPath);
            Logger.Debug("Writing MD5 checksum '{Md5}' to '{Path}'", subItem.ResourceMd5, ServerModPath.ResourceMd5);
            var size = new DirectoryInfo(ServerModPath.Minecraft.Root).EnumerateFiles("*", SearchOption.AllDirectories)
                .Sum(f => f.Length);
            await FileHelper.WriteAllTextAsync(ServerModPath.ResourceMd5, JsonHelper.SerializeIndented(new
            {
                md5 = subItem.ResourceMd5,
                size
            }));
        }
    }

    private void InstallServerResources()
    {
        if (ServerModPath == null) throw new ArgumentNullException("ServerModPath");
        DirectoryHelper.Copy(ServerModPath.Minecraft.Root, Path.Minecraft.Root);
        if (Headless) RemoveInstalledServerModsExceptHeypixel();
    }

    private void RemoveInstalledServerModsExceptHeypixel()
    {
        if (ServerModPath == null) throw new ArgumentNullException("ServerModPath");
        if (!Directory.Exists(ServerModPath.Minecraft.Mods)) return;
        foreach (var item in (from path in Directory.EnumerateFiles(ServerModPath.Minecraft.Mods, "*",
                         SearchOption.TopDirectoryOnly)
                              where path.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)
                              select path).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            if (!DeclaresModId(item, "heypixel"))
                FileHelper.Delete(System.IO.Path.Combine(Path.Minecraft.Mods, System.IO.Path.GetFileName(item)));
    }

    private static bool DeclaresModId(string jarPath, string expectedModId)
    {
        try
        {
            using var zipArchive = ZipFile.OpenRead(jarPath);
            var zipArchiveEntry = zipArchive.Entries.FirstOrDefault(entry =>
                string.Equals(entry.FullName, "META-INF/neoforge.mods.toml", StringComparison.OrdinalIgnoreCase));
            if (zipArchiveEntry == null) return false;
            using var streamReader = new StreamReader(zipArchiveEntry.Open());
            var inModsSection = false;
            while (true)
            {
                var line = streamReader.ReadLine();
                if (line == null) return false;
                var trimmed = RemoveTomlComment(line).Trim();
                if (trimmed.Length == 0) continue;
                if (trimmed.StartsWith("[", StringComparison.Ordinal))
                {
                    inModsSection = string.Equals(trimmed, "[[mods]]", StringComparison.Ordinal);
                    continue;
                }

                if (!inModsSection) continue;
                var equalsIndex = trimmed.IndexOf('=');
                if (equalsIndex >= 0 && string.Equals(trimmed.Substring(0, equalsIndex).Trim(), "modId",
                        StringComparison.Ordinal))
                {
                    var rawValue = trimmed.Substring(equalsIndex + 1).Trim();
                    if (TryReadTomlString(rawValue, out var modId) &&
                        string.Equals(modId, expectedModId, StringComparison.Ordinal)) return true;
                }
            }
        }
        catch (InvalidDataException innerException)
        {
            throw new InvalidDataException("Invalid mod JAR: " + jarPath, innerException);
        }
    }

    private static string RemoveTomlComment(string line)
    {
        var quote = '\0';
        var escaped = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (quote == '"' && ch == '\\' && !escaped)
            {
                escaped = true;
                continue;
            }

            if (escaped || (ch != '"' && ch != '\''))
            {
                if (ch == '#' && quote == '\0') return line.Substring(0, i);
            }
            else if (quote != ch)
            {
                if (quote == '\0') quote = ch;
            }
            else
            {
                quote = '\0';
            }

            escaped = false;
        }

        return line;
    }

    private static bool TryReadTomlString(string value, out string result)
    {
        if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0])
        {
            result = value.Substring(1, value.Length - 2);
            return true;
        }

        result = string.Empty;
        return false;
    }

    public async Task PrepareBaseVersionAsync(CancellationToken cancellationToken)
    {
        var patch = await Session.GetGamePatchInfoAsync(EnumGameVersion.None);

        Task PrepareBaseVersion(string? overrideMd5 = null)
        {
            return PreparePackageAsync(ShadowJavaStep.BaseVersion, patch.Md5, patch.Name, patch.Url,
                overrideMd5 ?? Path.GameBaseMd5, Path.Temp, cancellationToken, null, InstallVersion);
        }

        await PrepareBaseVersion();
        if (!Directory.Exists(Path.Minecraft.Assets)) await PrepareBaseVersion(string.Empty);
    }

    public async Task PrepareVersionAsync(CancellationToken cancellationToken)
    {
        var patch = await Session.GetGamePatchInfoAsync(Version);

        Task PrepareCoreLib()
        {
            return PreparePackageAsync(ShadowJavaStep.CoreLib, patch.CoreLibMd5, patch.CoreLibName, patch.CoreLibUrl,
                string.Empty, Path.Temp, cancellationToken, null, InstallCoreLib);
        }

        Task PrepareVersion(string? overrideMd5 = null)
        {
            return PreparePackageAsync(ShadowJavaStep.GameVersion, patch.Md5, patch.Name, patch.Url,
                overrideMd5 ?? Path.GameVersionMd5, Path.Temp, cancellationToken, null, () =>
                {
                    InstallVersion();
                    PrepareCoreLib().ConfigureAwait(false).GetAwaiter().GetResult();
                });
        }

        await PrepareVersion();
        if (!File.Exists(Path.Minecraft.VersionJar) || !File.Exists(Path.Minecraft.VersionJson))
            await PrepareVersion(string.Empty);
        var filePath = System.IO.Path.Combine(Path.Minecraft.Libraries, "net", "neoforged", "fancymodloader", "loader",
            "10.0.36", "loader-10.0.36.jar");
        if (!File.Exists(Path.Minecraft.VersionDat) || (Version == EnumGameVersion.V_1_21_11 &&
                                                        FileHelper.ComputeMd5(filePath) ==
                                                        "8E7EF402F4D5F924C7D44612DA59795E")) await PrepareCoreLib();
    }

    private async Task PreparePackageAsync(ShadowJavaStep step, string md5, string name, string url, string md5Path,
        string outputPath, CancellationToken cancellationToken, Action? before = null, Action? after = null)
    {
        var md5Check = !string.IsNullOrEmpty(md5Path);
        if (md5Check)
        {
            if (FileHelper.ReadAllText(md5Path) == md5) return;
            Logger.Warning("MD5 checksum mismatch detected for '{Path}'. Expected: {ExpectedMd5}. Re-downloading.",
                md5Path, md5);
        }

        before?.Invoke();
        ReportProgress(EnumStepPhase.Download, step, 0);
        var zipPath = System.IO.Path.Combine(Path.Temp, name);
        await DownloadHelper.DownloadAsync(url, zipPath, p => { ReportProgress(EnumStepPhase.Download, step, p); }, 4,
            cancellationToken);
        await CompressionHelper.ExtractAsync(zipPath, outputPath,
            p => { ReportProgress(EnumStepPhase.Install, step, p); }, cancellationToken);
        FileHelper.Delete(zipPath);
        after?.Invoke();
        if (md5Check)
        {
            Logger.Debug("Writing MD5 checksum '{Md5}' to '{Path}'", md5, md5Path);
            await FileHelper.WriteAllTextAsync(md5Path, md5);
        }
    }

    private void InstallCoreLib()
    {
        var files = Directory.GetFiles(Path.GameCoreLibs);
        foreach (var text in files)
        {
            var fileName = System.IO.Path.GetFileName(text);
            string? text2;
            if (fileName.EndsWith(".json") || fileName.EndsWith(".dat"))
                text2 = System.IO.Path.Combine(Path.Minecraft.Version, fileName);
            else if (fileName.StartsWith("launchwrapper"))
                text2 = System.IO.Path.Combine(Path.Minecraft.Libraries, "net", "minecraft", "launchwrapper",
                    fileName.Substring("launchwrapper-", ".jar"), fileName);
            else if (fileName.StartsWith("forge"))
                text2 = System.IO.Path.Combine(Path.Minecraft.Libraries, "net", "minecraftforge", "forge",
                    fileName.Substring("forge-", ".jar"), fileName);
            else if (fileName.StartsWith("MercuriusUpdater"))
                text2 = System.IO.Path.Combine(Path.Minecraft.Libraries, "net", "minecraftforge", "MercuriusUpdater",
                    fileName.Substring("MercuriusUpdater-", ".jar"), fileName);
            else if (fileName.StartsWith("modlauncher"))
                text2 = System.IO.Path.Combine(Path.Minecraft.Libraries, "cpw", "mods", "modlauncher",
                    fileName.Substring("modlauncher-", ".jar"), fileName);
            else
                text2 = !fileName.StartsWith("loader")
                    ? null
                    : System.IO.Path.Combine(Path.Minecraft.Libraries, "net", "neoforged", "fancymodloader", "loader",
                        fileName.Substring("loader-", ".jar"), fileName);
            var text3 = text2;
            if (text3 != null)
            {
                Logger.Debug("Copying core library file '{FileName}' -> '{TargetPath}'", fileName, text3);
                FileHelper.Copy(text, text3);
            }
            else
            {
                Logger.Warning("Skipped unknown core library: '{FileName}'", fileName);
            }
        }

        DirectoryHelper.Delete(Path.GameCoreLibs);
    }

    private void InstallVersion() =>
        DirectoryHelper.Move(System.IO.Path.Combine(Path.Temp, ".minecraft"), Path.Minecraft.ToString());
}
