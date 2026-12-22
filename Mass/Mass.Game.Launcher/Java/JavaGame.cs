using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Helpers;
using Mass.Application.Models;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities.Mods;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Entities;
using Mass.Domain.ValueObjects;
using Mass.Game.Launcher.Entities.Java;
using Mass.Game.Launcher.Enums;
using Mass.Game.Launcher.Helpers;
using Mass.Game.Launcher.Java.Option;
using Mass.Game.Launcher.Paths;
using Mass.Game.Launcher.Values;
using Mass.Game.Proxy;
using Mass.Game.Proxy.Minecraft.Protocol;
using Serilog;

namespace Mass.Game.Launcher.Java;

public class JavaGame(EntityLaunchJavaGame args) : GameInstance
{
    private CancellationTokenSource? _tokenSource;

    private readonly Queue<string> _recentLog = new();

    private bool _crashDetectedByLog;

    private readonly object _logLock = new();

    public readonly string Name = args.Name;

    public readonly DesktopSession Session = args.Session;

    public readonly string GameId = args.GameId;

    public readonly EnumGameType GameType = args.GameType;

    public readonly EnumGameVersion GameVersion = args.GameVersion;

    public readonly string ServerAddress = args.ServerAddress;

    public readonly int ServerPort = args.ServerPort;

    private static readonly int TotalStep = Enum.GetValues(typeof(JavaStep)).Length;

    private JavaLog Log { get; } = new JavaLog(args.GameVersion);

    private CancellationTokenSource? ReconnectCts { get; set; }

    private JavaGameOption? GameOptions { get; set; }

    public List<ComponentPath>? Components { get; set; }

    public ServerModPath? ServerModPath { get; set; }

    private static ILogger Logger { get; } = Serilog.Log.Logger.Category("JavaGame");

    public bool Starting { get; set; }

    public List<ulong> ComponentList { get; set; } = [];

    public string ModHashList { get; set; } = string.Empty;

    public bool Launched { get; private set; }

    private Process? Process { get; set; }

    private static JavaTask Task { get; } = new();

    private JavaGameValue Value { get; } = JavaGameValue.Get(args.GameValue);

    private JavaGamePath Path { get; } = new JavaGamePath(args);

    public EntityProgress Progress { get; set; } = new EntityProgress(EnumStepPhase.Wait, 0, 0, 0, "正在启动中");

    public EnumStepPhase LastPhase { get; set; }

    public JavaStep LastStep { get; set; }

    private GameProxy? Proxy { get; set; }

    private JavaRpc? Rpc { get; set; }

    private JavaAuthenticator? Authenticator { get; set; }

    public bool HasExited { get; private set; }

    public int ExitCode { get; private set; }

    public int ProcessId { get; private set; }

    public event Action<JavaGame>? GameProgressChanged;

    public event Action? Disposed;

    private void LaunchPreCheck()
    {
        if (!Directory.GetCurrentDirectory().Contains(' '))
        {
            return;
        }
        throw new ArgumentException("程序路径中包含空格");
    }

    private async Task LaunchStepsAsync()
    {
        _tokenSource = new CancellationTokenSource();
        await Task.CallPrepareJre(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareBaseVersion(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareVersion(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        PrepareMods();
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareComponents(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        InstallComponents();
        _tokenSource.Token.ThrowIfCancellationRequested();
        await Task.CallPrepareServerResource(this, _tokenSource.Token);
        _tokenSource.Token.ThrowIfCancellationRequested();
        InstallServerResources();
        _tokenSource.Token.ThrowIfCancellationRequested();
        InstallServerMods();
        _tokenSource.Token.ThrowIfCancellationRequested();
        PrepareStart();
        await StartGameAsync(_tokenSource.Token);
        WaitWindow();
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
        Process = null;
        try
        {
            Proxy?.Dispose();
        }
        catch (Exception exception4)
        {
            Logger.Error(exception4, "Failed to dispose proxy");
        }
        Proxy = null;
        try
        {
            Rpc?.Dispose();
        }
        catch (Exception exception5)
        {
            Logger.Error(exception5, "Failed to dispose rpc service");
        }
        Rpc = null;
        try
        {
            Authenticator?.Dispose();
        }
        catch (Exception exception6)
        {
            Logger.Error(exception6, "Failed to dispose authentication service");
        }
        Authenticator = null;
        HasExited = false;
        ProcessId = 0;
        GameProgressChanged = null;
        try
        {
            Disposed?.Invoke();
        }
        catch (Exception exception7)
        {
            Logger.Error(exception7, "Failed to invoke dispose event");
        }
        Disposed = null;
        GC.SuppressFinalize(this);
    }

    private void WaitWindow()
    {
        if (Process != null)
        {
            ReportProgress(EnumStepPhase.Wait, JavaStep.GameWindow, 99u);
            Process.WaitForInputIdle();
            Launched = true;
            ReportProgress(EnumStepPhase.Complete, JavaStep.GameWindow, 0u, $"进程 {ProcessId} 已启动");
        }
    }

    private void OnDataReceived(object sender, DataReceivedEventArgs e)
    {
        _ = OnDataReceivedAsync(sender, e);
    }

    private async Task OnDataReceivedAsync(object sender, DataReceivedEventArgs e)
    {
        var data = e.Data;
        if (data == null)
        {
            return;
        }
        try
        {
            await OnDataReceivedAsync(data);
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Error while receiving game data");
        }
    }

    private async Task OnDataReceivedAsync(string line)
    {
        lock (_logLock)
        {
            _recentLog.Enqueue(line);
            if (_recentLog.Count > 500)
            {
                _recentLog.Dequeue();
            }
            if (!_crashDetectedByLog && (line.Contains("Crash report saved to") || line.Contains("This crash report has been saved to:") || line.Contains("An exception was thrown, the game will display an error screen and halt.")))
            {
                _crashDetectedByLog = true;
            }
        }
        if (line.Contains(Log.Disconnect))
        {
            await OnDisconnectedAsync();
        }
    }

    private async Task OnDisconnectedAsync()
    {
        if (ReconnectCts != null)
        {
            try
            {
                await ReconnectCts.CancelAsync();
                ReconnectCts.Dispose();
            }
            catch (Exception exception)
            {
                Logger.Warning(exception, "Failed to cancel previous reconnect attempt.");
            }
        }
        CancellationToken token = (ReconnectCts = new CancellationTokenSource()).Token;
        Logger.Information("Game disconnected from server.");
        if (!Value.Reconnect)
        {
            return;
        }
        try
        {
            Logger.Information("Waiting {delay}s before sending reconnect request.", Value.ReconnectDelay);
            await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(Value.ReconnectDelay), token);
            if (!token.IsCancellationRequested)
            {
                Logger.Information("Sending game reconnect request.");
                Rpc?.SendReconnect();
            }
        }
        catch (OperationCanceledException)
        {
            Logger.Information("Reconnect attempt canceled.");
        }
    }

    private void OnGameExit(object? sender, EventArgs e)
    {
        Complete = true;
        HasExited = true;
        if (Process != null)
        {
            ExitCode = Process.ExitCode;
            Logger.Debug("Game {Pid} exit with code {Code}.", ProcessId, ExitCode);
            Process.Exited -= OnGameExit;
            Process.OutputDataReceived -= OnDataReceived;
            Process.ErrorDataReceived -= OnDataReceived;
            Process.Dispose();
            SaveGameOptions();
            if (_crashDetectedByLog || ExitCode != 0)
            {
                Launched = false;
                ReportProgress(EnumStepPhase.Error, JavaStep.GameProcess, 0u, "游戏已崩溃，分析错误原因中");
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
                    ReportProgress(EnumStepPhase.Error, JavaStep.GameProcess, 0u, text);
                    return;
                }
                catch (Exception exception)
                {
                    Logger.Error(exception, "Failed to analyze crash");
                    ReportProgress(EnumStepPhase.Error, JavaStep.GameWindow, 0u, "游戏发生了崩溃，崩溃分析失败。");
                    return;
                }
            }
            ReportProgress(EnumStepPhase.Complete, JavaStep.GameProcess, 0u, $"进程 {ProcessId} 已退出");
        }
        else
        {
            ReportProgress();
        }
    }

    private void PrepareStart()
    {
        PrepareEnvironment();
        PrepareOptions();
    }

    private void PrepareEnvironment()
    {
        DirectoryHelper.Copy(Path.GameCustom, Path.Minecraft.Root);
        try
        {
            DirectoryHelper.Delete(Path.Minecraft.Assets);
            DirectoryHelper.Delete(Path.Minecraft.Libraries);
            DirectoryHelper.Delete(Path.Minecraft.Versions);
            WindowsHelper.CreateDirectoryLink(Path.BaseMinecraft.Assets, Path.Minecraft.Assets);
            WindowsHelper.CreateDirectoryLink(Path.BaseMinecraft.Libraries, Path.Minecraft.Libraries);
            WindowsHelper.CreateDirectoryLink(Path.BaseMinecraft.Versions, Path.Minecraft.Versions);
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Error while prepare game environment.");
        }
        try
        {
            FileHelper.WriteAllText(Path.Minecraft.ModSettings, JsonHelper.SerializeIndented(new EntityModSettings
            {
                NetworkEncrypt = (GameType != EnumGameType.LanGame)
            }));
        }
        catch (Exception exception2)
        {
            Logger.Warning(exception2, "Error while prepare mod settings.");
        }
    }

    private void PrepareOptions()
    {
        try
        {
            GameOptions = JavaGameOption.Open(args.GameVersion, Path.Minecraft.Options);
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Failed to load game options.");
        }
        if (GameOptions == null)
        {
            return;
        }
        try
        {
            var options = JavaGameOption.Open(args.GameVersion, Path.CustomOptions);
            GameOptions.Overwrite(options);
        }
        catch (Exception exception2)
        {
            Logger.Warning(exception2, "Failed to load game options.");
        }
        if (Value.SetChinese)
        {
            try
            {
                var text = "zh_" + ((args.GameVersion <= EnumGameVersion.V_1_10_2) ? "CN" : "cn");
                Logger.Information("Setting game language to {Language}.", text);
                GameOptions.Language = text;
            }
            catch (Exception exception3)
            {
                Logger.Warning(exception3, "Failed to set game language.");
            }
        }
        if (Value.SetSize)
        {
            try
            {
                Logger.Information("Setting game window size to ({Width},{Height}).", Value.WindowWidth, Value.WindowHeight);
                GameOptions.WindowSize = new Size(Value.WindowWidth, Value.WindowHeight);
            }
            catch (Exception exception4)
            {
                Logger.Warning(exception4, "Failed to set game window size.");
            }
        }
        if (Value.SetGuiScale)
        {
            try
            {
                Logger.Information("Setting game gui scale to {GuiScale}.", Value.GuiScale);
                GameOptions.GuiScale = (JavaGuiScale)Value.GuiScale;
            }
            catch (Exception exception5)
            {
                Logger.Warning(exception5, "Failed to set game gui scale.");
            }
        }
        if (!GameOptions.HasKey(GameOptions.Key.AutoJump))
        {
            try
            {
                Logger.Information("Setting game auto jump to {AutoJump}.", propertyValue: false);
                GameOptions.AutoJump = false;
            }
            catch (Exception exception6)
            {
                Logger.Warning(exception6, "Failed to set game auto jump.");
            }
        }
        if (!GameOptions.HasKey(GameOptions.Key.Narrator))
        {
            try
            {
                Logger.Information("Setting game narrator to {Narrator}.", JavaNarrator.Off);
                GameOptions.Narrator = JavaNarrator.Off;
            }
            catch (Exception exception7)
            {
                Logger.Warning(exception7, "Failed to set game narrator.");
            }
        }
        if (GameOptions.HasKey(GameOptions.Key.OnboardAccessibility))
        {
            return;
        }
        try
        {
            Logger.Information("Setting game onboard accessibility to {OnboardAccessibility}.", propertyValue: true);
            GameOptions.OnboardAccessibility = true;
        }
        catch (Exception exception8)
        {
            Logger.Warning(exception8, "Failed to set game onboard accessibility.");
        }
    }

    private void SaveGameOptions()
    {
        if (GameOptions == null || !Value.SaveOptions)
        {
            return;
        }
        Logger.Information("Saving game options.");
        try
        {
            JavaGameOption.Open(args.GameVersion, Path.CustomOptions).Overwrite(GameOptions);
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Failed to save game options.");
        }
    }

    public async Task PrepareComponentsAsync(CancellationToken cancellationToken)
    {
        List<ulong> componentList = ComponentList;
        componentList.AddRange((await Session.GetAuthItemsAsync(GameType, GameVersion)).ItemIdList);
        EntityItemDownload[] array = await Session.GetItemDownloadAsync([.. ComponentList]);
        ModHashList = JsonHelper.Serialize(Session.GetModHashList(array));
        List<ComponentPath> downloads = [];
        Components = [];
        EntityItemDownload[] array2 = array;
        foreach (EntityItemDownload entityItemDownload in array2)
        {
            var entitySubItemDownload = entityItemDownload.SubEntities.FirstOrDefault((EntitySubItemDownload s) => s.GameVersion == GameVersion);
            if (entitySubItemDownload == null)
            {
                Logger.Warning("Cannot found a component in {Json}", JsonHelper.Serialize(entityItemDownload));
                continue;
            }
            var componentPath = new ComponentPath(Path.GameBaseComponents, entityItemDownload, entitySubItemDownload);
            Components.Add(componentPath);
            if (componentPath.IsDirectory ? Directory.Exists(componentPath.Source) : File.Exists(componentPath.Source))
            {
                if (FileHelper.ReadAllText(componentPath.ComponentMd5) == entitySubItemDownload.ResourceMd5)
                {
                    continue;
                }
                Logger.Warning("MD5 checksum mismatch detected for '{Path}'. Expected: {ExpectedMd5}. Re-downloading.", componentPath.ComponentMd5, entitySubItemDownload.ResourceMd5);
                if (!componentPath.IsDirectory)
                {
                    File.Delete(componentPath.Source);
                }
                else
                {
                    DirectoryHelper.Delete(componentPath.Source);
                }
            }
            DirectoryHelper.Delete(componentPath.ComponentCache);
            downloads.Add(componentPath);
        }
        if (downloads.Count == 0)
        {
            return;
        }
        ReportProgress(EnumStepPhase.Download, JavaStep.Components, 0u);
        await DownloadHelper.DownloadAllAsync([.. downloads.Select((ComponentPath p) => (ResourceUrl: p.Item.ResourceUrl, ModZip: p.ComponentZip))], (int p) =>
        {
            ReportProgress(EnumStepPhase.Download, JavaStep.Components, (uint)p);
        }, Value.MaxConcurrency, cancellationToken);
        await CompressionHelper.ExtractAllAsync([.. downloads.Select((ComponentPath p) => (ModZip: p.ComponentZip, ModCache: p.ComponentCache))], (int p) =>
        {
            ReportProgress(EnumStepPhase.Install, JavaStep.Components, (uint)p);
        }, cancellationToken);
        foreach (ComponentPath path in downloads)
        {
            FileHelper.Delete(path.ComponentZip);
            if (path.IsDirectory)
            {
                var text = System.IO.Path.Combine(path.ComponentCache, "minecraft");
                if (!Directory.Exists(text))
                {
                    Logger.Warning("No component directory were found in {Path}. The launch process may fail.", path.ComponentCache);
                    continue;
                }
                DirectoryHelper.Copy(text, path.Source);
            }
            else
            {
                string[] array3 = [.. Directory.EnumerateFiles(path.ComponentCache, "*" + path.ComponentExtension, SearchOption.AllDirectories)];
                if (array3.Length == 0)
                {
                    Logger.Warning("No component files were found in {Path}. The launch process may fail.", path.ComponentCache);
                    DirectoryHelper.Delete(path.ComponentCache);
                    continue;
                }
                var text2 = array3.First();
                if (array3.Length > 1)
                {
                    Logger.Warning("Multiple Component files were found in {Path}. Only the first one will be processed: {ModPath}.", path.ComponentCache, text2);
                }
                Logger.Debug("Copying component file from {Source} to {Target}.", text2, path.Source);
                FileHelper.Copy(text2, path.Source);
            }
            Logger.Debug("Writing MD5 checksum '{Md5}' to '{Path}'", path.ComponentMd5, path.Item.ResourceMd5);
            await FileHelper.WriteAllTextAsync(path.ComponentMd5, path.Item.ResourceMd5);
            DirectoryHelper.Delete(path.ComponentCache);
        }
    }

    private void InstallComponents()
    {
        if (Components != null)
        {
            DirectoryHelper.Delete(Path.Minecraft.Mods);
            foreach (ComponentPath component in Components)
            {
                if (!component.IsDirectory)
                {
                    FileHelper.Copy(component.Source, System.IO.Path.Combine(Path.Minecraft.Root, component.Target));
                }
                else
                {
                    DirectoryHelper.Copy(component.Source, Path.Minecraft.Root);
                }
            }
            var javaGameOption = JavaGameOption.Open(args.GameVersion, Path.Minecraft.Options);
            string[] resourcePacks = [.. (from c in Components
                where c.IsResourcePack
                select c.ComponentName).Concat(javaGameOption.ResourcePacks).Distinct()];
            javaGameOption.ResourcePacks = resourcePacks;
            var componentPath = Components.FirstOrDefault((ComponentPath c) => c.IsShaderPack);
            if (componentPath != null)
            {
                FileHelper.WriteAllText(Path.Minecraft.OptionsShaders, "shaderPack=" + componentPath.ComponentName);
            }
            return;
        }
        throw new ArgumentNullException("Components");
    }

    private void InstallCoreLib()
    {
        var files = Directory.GetFiles(Path.GameCoreLibs);
        foreach (var text in files)
        {
            var fileName = System.IO.Path.GetFileName(text);
            string? text2;
            if (fileName.EndsWith(".json"))
            {
                text2 = System.IO.Path.Combine(Path.BaseMinecraft.Version, fileName);
            }
            else if (fileName.StartsWith("launchwrapper"))
            {
                text2 = System.IO.Path.Combine(Path.BaseMinecraft.Libraries, "net", "minecraft", "launchwrapper", fileName.Substring("launchwrapper-", ".jar"), fileName);
            }
            else if (fileName.StartsWith("forge"))
            {
                text2 = System.IO.Path.Combine(Path.BaseMinecraft.Libraries, "net", "minecraftforge", "forge", fileName.Substring("forge-", ".jar"), fileName);
            }
            else if (fileName.StartsWith("MercuriusUpdater"))
            {
                text2 = System.IO.Path.Combine(Path.BaseMinecraft.Libraries, "net", "minecraftforge", "MercuriusUpdater", fileName.Substring("MercuriusUpdater-", ".jar"), fileName);
            }
            else if (fileName.StartsWith("modlauncher"))
            {
                text2 = System.IO.Path.Combine(Path.BaseMinecraft.Libraries, "cpw", "mods", "modlauncher", fileName.Substring("modlauncher-", ".jar"), fileName);
            }
            else
            {
                text2 = ((!fileName.StartsWith("loader")) ? null : System.IO.Path.Combine(Path.BaseMinecraft.Libraries, "net", "neoforged", "fancymodloader", "loader", fileName.Substring("loader-", ".jar"), fileName));
            }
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

    public async Task PrepareJreAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(Path.JavaExe))
        {
            ReportProgress(EnumStepPhase.Download, JavaStep.Java, 0u);
            await DownloadHelper.DownloadAsync(Path.JavaUrl, Path.JavaZip, (int p) =>
            {
                ReportProgress(EnumStepPhase.Download, JavaStep.Java, (uint)p);
            }, Value.MaxConcurrency, cancellationToken);
            await CompressionHelper.ExtractAsync(Path.JavaZip, Path.Java, (int p) =>
            {
                ReportProgress(EnumStepPhase.Install, JavaStep.Java, (uint)p);
            }, cancellationToken);
            FileHelper.Delete(Path.JavaZip);
        }
    }

    public async Task PrepareServerResourceAsync(CancellationToken cancellationToken)
    {
        if (GameType == EnumGameType.NetGame)
        {
            EntityItemDownload entityItemDownload = await Session.GetItemDownloadAsync(Convert.ToUInt64(GameId));
            EntitySubItemDownload entitySubItemDownload = entityItemDownload.SubEntities.First();
            ServerModPath = new ServerModPath(args, Path.GameBase, entityItemDownload, entitySubItemDownload);
            await PreparePackageAsync(JavaStep.ServerResource, entitySubItemDownload.ResourceMd5, entitySubItemDownload.ResourceName, entitySubItemDownload.ResourceUrl, ServerModPath.ResourceMd5, ServerModPath.Resource, cancellationToken, () =>
            {
                DirectoryHelper.Delete(ServerModPath.Resource);
            }, () =>
            {
                DirectoryHelper.Delete(ServerModPath.Mods);
                DirectoryHelper.Copy(ServerModPath.Minecraft.Mods, ServerModPath.Mods);
                DirectoryHelper.Delete(ServerModPath.Minecraft.Mods);
            });
        }
    }

    private void InstallServerResources()
    {
        if (GameType == EnumGameType.NetGame)
        {
            if (ServerModPath == null)
            {
                throw new ArgumentNullException("ServerModPath");
            }
            if (!(FileHelper.ReadAllText(Path.GameRuntimeMd5) == ServerModPath.Item.ResourceMd5))
            {
                Logger.Warning("MD5 checksum mismatch detected for '{Path}'. Expected: {ExpectedMd5}. Re-installing.", Path.GameRuntimeMd5, ServerModPath.Item.ResourceMd5);
                DirectoryHelper.Copy(ServerModPath.Minecraft.Root, Path.Minecraft.Root);
                Logger.Debug("Writing MD5 checksum '{Md5}' to '{Path}'", Path.GameRuntimeMd5, ServerModPath.Item.ResourceMd5);
                FileHelper.WriteAllText(Path.GameRuntimeMd5, ServerModPath.Item.ResourceMd5);
            }
        }
    }

    private void InstallServerMods()
    {
        if (GameType == EnumGameType.NetGame)
        {
            if (ServerModPath == null)
            {
                throw new ArgumentNullException("ServerModPath");
            }
            DirectoryHelper.Copy(ServerModPath.Mods, Path.Minecraft.Mods);
        }
    }

    public async Task PrepareBaseVersionAsync(CancellationToken cancellationToken)
    {
        EntityGameClientPatch entityGameClientPatch = await Session.GetGamePatchInfoAsync(EnumGameVersion.None);
        await PreparePackageAsync(JavaStep.BaseVersion, entityGameClientPatch.Md5, entityGameClientPatch.Name, entityGameClientPatch.Url, Path.GameBaseMd5, Path.GameBase, cancellationToken);
    }

    public async Task PrepareVersionAsync(CancellationToken cancellationToken)
    {
        EntityGameClientPatch patch = await Session.GetGamePatchInfoAsync(GameVersion);
        await PreparePackageAsync(JavaStep.GameVersion, patch.Md5, patch.Name, patch.Url, Path.GameVersionMd5, Path.GameBase, cancellationToken, null, () =>
        {
            try
            {
                FileHelper.Copy(Path.GameAuthenticationDllSource, Path.BaseMinecraft.GameAuthenticationDll);
            }
            catch (Exception exception)
            {
                Logger.Warning(exception, "Could not copy game authentication runtime.");
            }
        });
        await PreparePackageAsync(JavaStep.CoreLib, patch.CoreLibMd5 + "_v2", patch.CoreLibName, patch.CoreLibUrl, Path.GameCoreLibMd5, Path.Cache, cancellationToken, null, InstallCoreLib);
    }

    private async Task PreparePackageAsync(JavaStep step, string md5, string name, string url, string md5Path, string outputPath, CancellationToken cancellationToken, Action? before = null, Action? after = null)
    {
        if (FileHelper.ReadAllText(md5Path) == md5)
        {
            return;
        }
        Logger.Warning("MD5 checksum mismatch detected for '{Path}'. Expected: {ExpectedMd5}. Re-downloading.", md5Path, md5);
        before?.Invoke();
        ReportProgress(EnumStepPhase.Download, step, 0u);
        var zipPath = System.IO.Path.Combine(Path.Files, name);
        await DownloadHelper.DownloadAsync(url, zipPath, (int p) =>
        {
            ReportProgress(EnumStepPhase.Download, step, (uint)p);
        }, Value.MaxConcurrency, cancellationToken);
        await CompressionHelper.ExtractAsync(zipPath, outputPath, (int p) =>
        {
            ReportProgress(EnumStepPhase.Install, step, (uint)p);
        }, cancellationToken);
        FileHelper.Delete(zipPath);
        after?.Invoke();
        Logger.Debug("Writing MD5 checksum '{Md5}' to '{Path}'", md5, md5Path);
        await FileHelper.WriteAllTextAsync(md5Path, md5);
    }

    public void StartLaunch()
    {
        System.Threading.Tasks.Task.Run(() => LaunchAsync());
    }

    private async Task LaunchAsync()
    {
        Starting = true;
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
            ReportProgress(EnumStepPhase.Error, LastStep, 0u, "启动失败于 " + GetStepName(LastPhase, LastStep) + ": " + ex.Message);
            Failed = true;
        }
        finally
        {
            Starting = false;
        }
    }

    private void ReportProgress(EnumStepPhase phase, JavaStep step, uint percentage, string message = "")
    {
        Progress = new EntityProgress(phase, (int)step, TotalStep, (int)percentage, GetStepMessage(phase, step, message));
        ReportProgress();
        LastPhase = phase;
        LastStep = step;
    }

    public void ReportProgress()
    {
        GameProgressChanged?.Invoke(this);
    }

    private string GetStepMessage(EnumStepPhase phase, JavaStep step, string message = "")
    {
        if (phase == EnumStepPhase.Error || phase == EnumStepPhase.Complete)
        {
            return message;
        }
        return "正在" + GetStepName(phase, step);
    }

    private string GetStepName(EnumStepPhase phase, JavaStep step)
    {
        if (phase == EnumStepPhase.Download)
        {
            return step switch
            {
                JavaStep.Java => "下载Java",
                JavaStep.Components => "下载核心组件",
                JavaStep.GameVersion => "下载游戏版本",
                JavaStep.ServerResource => "下载服务器模组",
                JavaStep.GameProcess => "启动游戏",
                JavaStep.BaseVersion => "下载底包",
                JavaStep.CoreLib => "下载核心支持库",
                JavaStep.GameWindow => $"等待游戏窗口 Pid: {ProcessId}",
                _ => "处理启动阶段"
            };
        }
        if (phase == EnumStepPhase.Install)
        {
            switch (step)
            {
                case JavaStep.GameVersion:
                    return "安装游戏版本";
                case JavaStep.Components:
                    return "安装核心组件";
                case JavaStep.CoreLib:
                    return "安装核心支持库";
                case JavaStep.ServerResource:
                    return "安装服务器模组";
                case JavaStep.Java:
                    return "安装Java";
                case JavaStep.BaseVersion:
                    return "安装底包";
            }
        }
        return step switch
        {
            JavaStep.GameProcess => "启动游戏",
            JavaStep.GameWindow => $"等待游戏窗口 Pid: {ProcessId}",
            _ => "处理启动阶段"
        };
    }

    private void PrepareMods()
    {
        DirectoryHelper.Delete(Path.Minecraft.Mods);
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
        var percentage = 0;
        void Report()
        {
            ReportProgress(EnumStepPhase.Wait, JavaStep.GameProcess, (uint)percentage);
            percentage += 25;
        }

        token.ThrowIfCancellationRequested();
        Report();
        var socketPort = NetHelper.GetAvailablePort();
        Authenticator = new JavaAuthenticator(Session, GameType, GameId, GameVersion.GetVersionName(), ModHashList);
        Authenticator.StartListening(socketPort);
        token.ThrowIfCancellationRequested();
        Report();
        var serverAddress = ServerAddress;
        var serverPort = ServerPort;
        if (ProtocolManager.HasGame(GameId))
        {
            serverAddress = "127.0.0.1";
            serverPort = NetHelper.GetAvailablePort();
            Proxy = new GameProxy(new EntityLaunchGameProxy(Session, GameId, GameType, GameVersion, ModHashList, Name, ServerAddress, ServerPort)
            {
                Value = args.ProxyValue,
                IsGame = true
            })
            {
                BlockIrcMessages = args.BlockIrcMessages
            };
            await Proxy.ListenAsync(serverPort);
        }
        token.ThrowIfCancellationRequested();
        var availablePort = NetHelper.GetAvailablePort();
        Rpc = new JavaRpc(Session, GameType, GameVersion, serverAddress, serverPort, Name);
        Rpc.StartListen(availablePort);
        Report();
        var arguments = JavaCommand.Build(Session, Path.BaseMinecraft, Path.Minecraft, args.GameType, args.GameVersion, socketPort, availablePort, GameId, serverAddress, serverPort, Name, Value.MaxMemory * 1024, isFilter: true);
        if (Value.SetSize && GameVersion >= EnumGameVersion.V_1_18)
        {
            arguments += $" --width {Value.WindowWidth}";
            arguments += $" --height {Value.WindowHeight}";
        }
        token.ThrowIfCancellationRequested();
        Report();
        Process = new Process
        {
            StartInfo = new ProcessStartInfo(Path.JavaExe, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.Minecraft.Root,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            },
            EnableRaisingEvents = true
        };
        Process.OutputDataReceived += OnDataReceived;
        Process.ErrorDataReceived += OnDataReceived;
        Process.Exited += OnGameExit;
        Process.Start();
        ProcessId = Process.Id;
        Process.BeginOutputReadLine();
        Process.BeginErrorReadLine();
        Report();
    }

    public override string ToString()
 => Progress.ToString();
}
