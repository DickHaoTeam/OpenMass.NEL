using System;
using Mass.WinUI.Helpers;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace Mass.WinUI.Controls;

public sealed partial class PaymentDialog : ContentDialog
{
    private bool _closedCallByButton;

    private Storyboard? _skeletonPulse;

    private XamlRoot? _trackedXamlRoot;

    public PaymentDialog()
    {
        InitializeComponent();
        Closing += PaymentDialogClosing;
        PrimaryButtonClick += PaymentDialogPrimaryButtonClick;
        Opened += PaymentDialogOpened;
        var dataContext = DataContext;
        if (dataContext is not PaymentViewModel dataContext2) return;
        dataContext2.GetInfoBar += GetInfoBar;
        dataContext2.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == "CurrentPage") UpdateContentHeight();
            if (e.PropertyName == "IsLoading" && !dataContext2.IsLoading) StopSkeletonAnimation();
        };
        Unloaded += (_, _2) =>
        {
            _trackedXamlRoot?.Changed -= XamlRootOnChanged;
            _trackedXamlRoot = null;

            (DataContext as IDisposable)?.Dispose();
        };
    }

    private void PaymentDialogPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args) => _closedCallByButton = true;

    private void PaymentDialogClosing(ContentDialog sender, ContentDialogClosingEventArgs args)
    {
        if (!_closedCallByButton) args.Cancel = true;
    }

    private void PaymentDialogOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        if (XamlRoot is not null)
        {
            _trackedXamlRoot = XamlRoot;
            _trackedXamlRoot.Changed += XamlRootOnChanged;
            UpdateContentHeight();
            StartSkeletonAnimation();
        }
    }

    private void StartSkeletonAnimation()
    {
        _skeletonPulse = new Storyboard
        {
            RepeatBehavior = RepeatBehavior.Forever,
            AutoReverse = true
        };
        var doubleAnimation = new DoubleAnimation
        {
            From = 0.45,
            To = 1.0,
            Duration = new Duration(TimeSpan.FromMilliseconds(900.0))
        };
        Storyboard.SetTarget(doubleAnimation, PaymentSkeletonInner);
        Storyboard.SetTargetProperty(doubleAnimation, "Opacity");
        _skeletonPulse.Children.Add(doubleAnimation);
        _skeletonPulse.Begin();
    }

    private void StopSkeletonAnimation()
    {
        _skeletonPulse?.Stop();
        _skeletonPulse = null;
    }

    private void XamlRootOnChanged(XamlRoot sender, XamlRootChangedEventArgs args) => UpdateContentHeight();

    private void UpdateContentHeight()
    {
        if (XamlRoot is not null)
        {
            if (DataContext is not PaymentViewModel { CurrentPage: -2 or -1 })
            {
                var val = XamlRoot.Size.Height - 160.0;
                RootContent.Height = Math.Max(320.0, Math.Min(600.0, val));
            }
            else
            {
                RootContent.ClearValue(HeightProperty);
            }
        }
    }

    private InfoBarDelegate GetInfoBar()
        => new(InfoBarHost);
}
