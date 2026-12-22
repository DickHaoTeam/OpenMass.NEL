using System;
using Mass.Application.Services;
using Mass.WinUI.Helpers;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Controls;

public sealed partial class ReferralDialog : ContentDialog
{
    private XamlRoot? _trackedXamlRoot;

    public ReferralDialog()
    {
        InitializeComponent();
        Opened += OnOpened;
        Unloaded += (_, _2) =>
        {
            _trackedXamlRoot?.Changed -= OnXamlRootChanged;
            _trackedXamlRoot = null;

            (DataContext as IDisposable)?.Dispose();
        };
        var dataContext = DataContext;
        if (dataContext is not ReferralViewModel vm) return;
        vm.GetInfoBar += GetInfoBar;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == "IsLoading" && !vm.IsLoading) StopSkeletonAnimation();
        };
    }

    private void OnOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        if (XamlRoot is not null)
        {
            _trackedXamlRoot = XamlRoot;
            _trackedXamlRoot.Changed += OnXamlRootChanged;
            UpdateContentHeight();
            StartSkeletonAnimation();
        }
    }

    private void StartSkeletonAnimation()
    {
    }

    private void StopSkeletonAnimation()
    {
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => UpdateContentHeight();

    private void UpdateContentHeight()
    {
        if (XamlRoot is not null)
        {
            var val = XamlRoot.Size.Height - 160.0;
            RootContent.Height = Math.Max(380.0, Math.Min(640.0, val));
        }
    }

    private async void OnReferralHelpClick(object sender, object e) =>
        await LauncherHelper.LaunchUriAsync(MassService.Instance.Version?.DocUrl + "/mass/usage/referral.html");

    private InfoBarDelegate GetInfoBar()
        => new(InfoBarHost);
}
