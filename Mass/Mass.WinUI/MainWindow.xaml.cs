using Mass.Application.Services;
using Mass.WinUI.Controls;
using Mass.WinUI.Helpers;
using Mass.WinUI.Managers;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI;

public sealed partial class MainWindow
{
    public MainWindow()
    {
        var mainWindow = this;
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        var overlappedPresenter = OverlappedPresenter.CreateForDialog();
        overlappedPresenter.PreferredMinimumWidth = 1450;
        overlappedPresenter.PreferredMinimumHeight = 800;
        overlappedPresenter.IsResizable = true;
        overlappedPresenter.IsMaximizable = true;
        overlappedPresenter.IsMinimizable = true;
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.SetPresenter(overlappedPresenter);
        var content = Content;
        var fe = content as FrameworkElement;
        if (fe is not null)
        {
            fe.RequestedTheme = SettingsManager.Instance.Theme;
            UpdateTitleBarPreferredTheme(fe);
            fe.ActualThemeChanged += delegate { mainWindow.UpdateTitleBarPreferredTheme(fe); };
        }

        SystemBackdrop = ThemeHelper.GetBackdrop();
        AppWindow.Closing += AppWindowClosing;
        NotificationPanel.Register(LoginNotificationPanel);
    }

    public void SwitchToMainMode()
    {
        if (MassService.Instance.User != null)
        {
            var rootGrid = (Grid)Content;
            var notifPanel = new NotificationPanel
            {
                Margin = new Thickness(0.0, 0.0, 16.0, 16.0),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom
            };
            LoginOverlay.Visibility = Visibility.Collapsed;
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
            {
                rootGrid.Children.Insert(0, new MainContent());
                rootGrid.Children.Insert(1, notifPanel);
                NotificationPanel.Register(notifPanel);
                DragDropManager.Register(this);
                App.Logger.Debug("MainWindow switched to main mode.");
            });
        }
    }

    public void UpdateTitleBarPreferredTheme(FrameworkElement fe)
    {
        var titleBar = AppWindow.TitleBar;
        var actualTheme = fe.ActualTheme;
        var preferredTheme = actualTheme == ElementTheme.Light ? TitleBarTheme.Light :
            actualTheme != ElementTheme.Dark ? TitleBarTheme.UseDefaultAppMode : TitleBarTheme.Dark;
        titleBar.PreferredTheme = preferredTheme;
    }

    private void AppWindowClosing(object sender, object args) =>
        App.Current.AppClosing(false, (AppWindow)sender, (AppWindowClosingEventArgs)args);
}
