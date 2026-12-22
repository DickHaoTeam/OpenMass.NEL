using System;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Application.Managers;
using Mass.Application.Models;
using Mass.Bedrock.Proxy;
using Mass.Common.Helpers;
using Mass.Game.Launcher.Cpp;
using Mass.Game.Launcher.Java;
using Mass.Game.Proxy;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Matrix.Core.Java;

namespace Mass.WinUI.Models;

public partial class GameInstanceModel : ObservableObject, IDisposable
{
    public GameInstanceModel(GameInstance instance)
    {
        Title = string.Empty;
        Executor = string.Empty;
        Name = string.Empty;
        StateText = string.Empty;
        OperationText = string.Empty;
        CloseText = string.Empty;
        Instance = instance;
        Title = instance.Title;
        ImageUrl = instance.ImageUrl;
        LaunchTime = instance.LaunchTime;
        Refresh(instance);
        var instance2 = Instance;
        if (instance2 is GameProxy gameProxy)
        {
            gameProxy.ConnectionChanged += Refresh;
        }
        else if (instance2 is not JavaGame javaGame)
        {
            if (instance2 is ShadowJavaGame shadowJavaGame)
                shadowJavaGame.GameProgressChanged += Refresh;
            else if (instance2 is CppGame cppGame) cppGame.GameProgressChanged += Refresh;
        }
        else
        {
            javaGame.GameProgressChanged += Refresh;
        }
    }

    [ObservableProperty] public partial string Title { get; set; }

    [ObservableProperty] public partial string Executor { get; set; }

    [ObservableProperty] public partial string Name { get; set; }

    [ObservableProperty] public partial DateTime LaunchTime { get; set; }

    [ObservableProperty] public partial bool State { get; set; }

    [ObservableProperty] public partial string StateText { get; set; }

    [ObservableProperty] public partial string OperationText { get; set; }

    [ObservableProperty] public partial string CloseText { get; set; }

    [ObservableProperty] public partial string ImageUrl { get; set; }


    public GameInstance Instance { get; set; }

    public string LaunchTimeText => string.Format(LocalizationSource.Instance["Instance_Label_LaunchTimeFormat"],
        LaunchTime.ToString("yyyy/MM/dd HH:mm:ss"));

    public string ExecutorText => string.Format(LocalizationSource.Instance["Instance_Label_ExecutorFormat"], Executor);

    public string GameNameText
    {
        get
        {
            if (Instance is not ShadowJavaGame)
                return string.Format(LocalizationSource.Instance["Instance_Label_GameNameFormat"], Name);
            return string.Format(LocalizationSource.Instance["Instance_Label_SerialNumberFormat"], Name);
        }
    }

    public bool HasNativeProtocolHelp => Instance is ShadowJavaGame;

    public string NativeProtocolHelpText
    {
        get
        {
            if (!(Instance is ShadowJavaGame { ClientType: var clientType })) return string.Empty;
            var flag = (uint)(clientType - 4) <= 1u;
            return LocalizationSource.Instance[
                flag ? "Instance_ToolTip_EchoClientNativeProtocol" : "Instance_ToolTip_ShadowClientNativeProtocol"];
        }
    }

    public void Dispose()
    {
        var instance = Instance;
        if (instance is not GameProxy gameProxy)
        {
            if (instance is not JavaGame javaGame)
            {
                if (instance is not ShadowJavaGame shadowJavaGame)
                {
                    if (instance is CppGame cppGame) cppGame.GameProgressChanged -= Refresh;
                }
                else
                {
                    shadowJavaGame.GameProgressChanged -= Refresh;
                }
            }
            else
            {
                javaGame.GameProgressChanged -= Refresh;
            }
        }
        else
        {
            gameProxy.ConnectionChanged -= Refresh;
        }

        GC.SuppressFinalize(this);
    }

    private void Refresh(object instance)
    {
        var instance2 = (GameInstance)instance;
        DispatcherManager.DispatcherRun(() =>
        {
            if (instance2 is BedrockProxy bedrockProxy)
            {
                Name = bedrockProxy.Name;
                Executor = bedrockProxy.Session.UserId + "（" + bedrockProxy.Session.UserDetail?.Name + "）";
                State = true;
                OperationText = LocalizationSource.Instance["Instance_Operation_Details"];
                StateText = $"127.0.0.1:{bedrockProxy.ProxyPort}";
                CloseText = LocalizationSource.Instance["Instance_Operation_CloseProxy"];
                return;
            }

            if (instance2 is GameProxy gameProxy)
            {
                Name = gameProxy.Name;
                Executor = gameProxy.Session.UserId + "（" + gameProxy.Session.UserDetail?.Name + "）";
                State = gameProxy.Connection != null;
                OperationText = LocalizationSource.Instance["Instance_Operation_Details"];
                StateText =
                    $"127.0.0.1:{gameProxy.ProxyPort} {(State ? LocalizationSource.Instance["Desktop_Label_Connected"] : LocalizationSource.Instance["Desktop_Label_NotConnected"])}";
                CloseText = LocalizationSource.Instance["Instance_Operation_CloseProxy"];
                return;
            }

            if (instance2 is JavaGame javaGame)
            {
                Name = javaGame.Name;
                Executor = javaGame.Session.UserId + "（" + javaGame.Session.UserDetail?.Name + "）";
                State = javaGame.Launched;
                OperationText = LocalizationSource.Instance["Instance_Operation_Resources"];
                StateText = javaGame.ToString();
                CloseText = GetCloseText(javaGame.ProcessId == 0, javaGame.HasExited, javaGame.Failed);
                return;
            }

            if (instance2 is ShadowJavaGame shadowJavaGame)
            {
                Name = shadowJavaGame.SerialNumber;
                Executor = shadowJavaGame.Session.UserId + "（" + shadowJavaGame.Session.UserDetail?.Name + "）";
                State = shadowJavaGame.ProcessId != 0 && !shadowJavaGame.HasExited;
                OperationText = LocalizationSource.Instance["Instance_Operation_Resources"];
                StateText = shadowJavaGame.ToString();
                CloseText = GetCloseText(shadowJavaGame.ProcessId == 0, shadowJavaGame.HasExited, shadowJavaGame.Failed);
                return;
            }

            if (instance2 is not CppGame cppGame) return;
            Name = cppGame.Name;
            Executor = cppGame.Session.UserId + "（" + cppGame.Session.UserDetail?.Name + "）";
            State = cppGame.Launched;
            OperationText = LocalizationSource.Instance["Instance_Operation_Resources"];
            StateText = cppGame.ToString();
            CloseText = GetCloseText(cppGame.ProcessId == 0, cppGame.HasExited, cppGame.Failed);

            static string GetCloseText(bool noProcess, bool hasExited, bool failed)
            {
                if (noProcess)
                    return LocalizationSource.Instance[failed
                        ? "Instance_Operation_DeleteInstance"
                        : "Instance_Operation_CancelTask"];
                return LocalizationSource.Instance[hasExited || failed
                    ? "Instance_Operation_DeleteInstance"
                    : "Instance_Operation_CloseGame"];
            }
        });
    }

    public void Close()
    {
        try
        {
            Instance.Dispose();
            GrowlHelper.Success(LocalizationSource.Instance["Instance_Message_ClosedSuccess"], Executor);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to close the instance.");
            GrowlHelper.Error(LocalizationSource.Instance["Instance_Error_CloseFailed"], ex.Message);
        }

        GameInstanceManager.Remove(Instance);
    }

    public async Task Operation()
    {
        var instance = Instance;
        if (instance is GameProxy proxy)
        {
            await DialogHelper.ShowGameProxyDialogAsync(proxy);
        }
        else if (instance is JavaGame javaGame)
        {
            var text = Path.Combine(Directory.GetCurrentDirectory(), "data", "game", "runtime", javaGame.GameId,
                javaGame.Name, ".minecraft");
            DirectoryHelper.Create(text);
            ProcessHelper.OpenDirectory(text);
        }
        else if (instance is not ShadowJavaGame)
        {
            if (instance is CppGame cppGame)
            {
                var text2 = Path.Combine(Directory.GetCurrentDirectory(), "data", "game", "runtime", cppGame.GameId,
                    cppGame.Name);
                DirectoryHelper.Create(text2);
                ProcessHelper.OpenDirectory(text2);
            }
        }
        else
        {
            var text3 = Path.Combine(NeteaseHelper.DownloadPath, "Game", ".minecraft");
            DirectoryHelper.Create(text3);
            ProcessHelper.OpenDirectory(text3);
        }
    }
}
