using System;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Managers;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Controls;

public sealed partial class AddAccountDialog : ContentDialog, IDisposable
{
    private bool _closedCallByButton;

    public AddAccountDialog(AccountViewModel dataContext)
    {
        DataContext = dataContext;
        InitializeComponent();
        Closing += AddDesktopAccountDialogClosing;
        PrimaryButtonClick += AddDesktopAccountDialogPrimaryButtonClick;
        dataContext.RequestCloseDialog += Close;
        dataContext.GetInfoBar += GetInfoBar;
    }

    public bool FromHistoryAccount { get; set; }

    public void Dispose()
    {
        if (DataContext is AccountViewModel accountViewModel)
        {
            accountViewModel.RequestCloseDialog -= Close;
            accountViewModel.GetInfoBar -= GetInfoBar;
        }
    }

    private void AddDesktopAccountDialogPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args) => _closedCallByButton = true;

    private void AddDesktopAccountDialogClosing(ContentDialog sender, ContentDialogClosingEventArgs args)
    {
        if (!_closedCallByButton) args.Cancel = true;
    }

    private void Close()
    {
        if (DataContext is not AccountViewModel accountViewModel) return;
        switch (SettingsManager.Instance.CloseLoginWindow)
        {
            default:
                return;
            case EnumCloseLoginWindowMode.HistoryLoginOnly:
                if (!FromHistoryAccount) return;
                break;
            case EnumCloseLoginWindowMode.FirstLoginOnly:
                if (FromHistoryAccount) return;
                break;
            case EnumCloseLoginWindowMode.Always:
                break;
        }

        _closedCallByButton = true;
        Hide();
        App.Logger.Debug("Login window has been automatically closed.");
        accountViewModel.RequestCloseDialog -= Close;
    }

    private InfoBarDelegate GetInfoBar()
        => new(InfoBarHost);
}
