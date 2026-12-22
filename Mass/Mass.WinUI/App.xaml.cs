using System;
using System.Text;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Services;
using Mass.Common.Extensions;
using Mass.Common.Localization;
using Mass.Game.Proxy;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Managers;
using Mass.WinUI.Models.Messages;
using Matrix.Core.Managers;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Serilog;

namespace Mass.WinUI;

public partial class App : Microsoft.UI.Xaml.Application
{
    public App()
    {
        EventManager.RegisterUnhandledException(this);
        InitializeComponent();
    }

    public static ILogger Logger { get; } = Log.Logger.Category("WinUI");

    public new static App Current => (App)Microsoft.UI.Xaml.Application.Current;

    public Window? Window { get; private set; }

    public FrameworkElement RootElement => Window?.Content as FrameworkElement ??
                                           throw new NullReferenceException("App.Current.RootElement is null");

    public void SetAppRequestTheme(ElementTheme theme)
    {
        var window = Window;
        if (window is MainWindow mainWindow && window.Content is FrameworkElement frameworkElement)
        {
            frameworkElement.RequestedTheme = theme;
            mainWindow.UpdateTitleBarPreferredTheme(frameworkElement);
            WeakReferenceMessenger.Default.Send(new ThemeChangedMessage(theme));
        }
    }

    public void SetAppRequestBackdrop(EnumBackdropType backdrop) =>
        Window?.SystemBackdrop = ThemeHelper.GetBackdrop(backdrop);

    public void ShowMainWindow()
    {
        if (Window is not MainWindow mainWindow)
        {
            Window?.AppWindow.Destroy();
            Window = new MainWindow();
            WindowHelper.CenterOnScreen(Window);
            Window.AppWindow.ShowOnceWithRequestedStartupState();
            Window.Activate();
            Logger.Debug("Main window has been created.");
        }
        else
        {
            mainWindow.SwitchToMainMode();
            Logger.Debug("Main window switched to main mode.");
        }
    }

    public async void Logout()
    {
        MassService.Instance.Logout();
        await MassIrcService.Instance.DisconnectAsync();
        Window?.AppWindow.Destroy();
        ShowLoginWindow();
        Logger.Information("User logged out.");
    }

    private void ShowLoginWindow()
    {
        Window = new MainWindow();
        WindowHelper.CenterOnScreen(Window);
        Window.Activate();
        Logger.Debug("Main window (login mode) has been created.");
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        LoggerManager.Initialize();
        SettingsManager.Load();
        LocalizationManager.SetCulture(SettingsManager.Instance.Language);
        GameProxy.RegisterEvents();
        EventManager.RegisterEvents();
        MatrixEventManager.RegisterEvents();
        ContentManager.RegisterEvents();
        ShowLoginWindow();
    }

    public void AppClosing(bool closedByDirectWnd, AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (!closedByDirectWnd)
        {
            Logger.Warning("The application is exiting.");
            sender.Destroy();
            args.Cancel = true;
            Environment.Exit(0);
        }
    }
}
