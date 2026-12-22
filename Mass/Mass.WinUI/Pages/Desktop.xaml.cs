using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using Windows.Foundation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Desktop;
using Mass.Common.Helpers;
using Mass.WinUI.Controls;
using Mass.WinUI.Helpers;
using Mass.WinUI.Models;
using Mass.WinUI.Models.Messages;
using Mass.WinUI.ViewModels;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.Web.WebView2.Core;

namespace Mass.WinUI.Pages;

public sealed partial class Desktop : Page
{
    private WebView2? _webView2;

    public Desktop()
    {
        InitializeComponent();
        ((ObservableObject)(DataContext = new DesktopViewModel())).PropertyChanged += ViewModelPropertyChanged;
        LoadWebView2Command.Execute(null);
        Unloaded += DesktopUnloaded;
    }

    private void DesktopUnloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is DesktopViewModel desktopViewModel)
            desktopViewModel.PropertyChanged -= ViewModelPropertyChanged;
        _webView2?.Loaded -= WebView2Loaded;
        _webView2?.Close();
    }

    private void ViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "CurrentDisplayPage" && sender is DesktopViewModel desktopViewModel)
        {
            var flag = desktopViewModel.CurrentDisplayPage == 5;
            RootScroller.VerticalScrollMode = flag ? ScrollingScrollMode.Disabled : ScrollingScrollMode.Auto;
            RootScroller.VerticalScrollBarVisibility =
                flag ? ScrollingScrollBarVisibility.Hidden : ScrollingScrollBarVisibility.Auto;
        }
    }

    private void GridViewLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is GridView gridView && gridView.Parent is Grid) gridView.ItemClick += GridViewItemClick;
    }

    private void AutoSuggestBoxQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (DataContext is DesktopViewModel desktopViewModel) desktopViewModel.OnSearch(args);
    }

    private async void GridViewItemClick(object sender, ItemClickEventArgs e)
    {
        if (DataContext is DesktopViewModel desktopViewModel)
        {
            if (e.ClickedItem is DesktopSkinModel skin)
            {
                if (desktopViewModel.SelectedSkin != skin)
                {
                    await desktopViewModel.SelectSkin(skin);
                    if (_webView2?.CoreWebView2 != null)
                    {
                        var text = "http://mass.image/" +
                                   await NeteaseDesktop.DownloadPlayerSkinAsync(Path.Combine("data", "images"),
                                       skin.Skin.EntityId, skin.SourceImage);
                        _ = _webView2.CoreWebView2.ExecuteScriptAsync("window[\"skinViewer\"].loadSkin(\"" + text +
                                                                      "\")");
                    }
                }
            }
            else
            {
                App.Logger.Error("Click item is not DesktopSkinModel");
            }
        }
        else
        {
            App.Logger.Error("Current data context is not DesktopViewModel");
        }
    }

    private void GridLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Grid gv)
        {
            SetActualHeight(null, null);
            RootScroller.SizeChanged += SetActualHeight;

            void SetActualHeight(object? s, SizeChangedEventArgs? _)
            {
                var num = RootScroller.ActualHeight - 132.0;
                if (num > 0.0) gv.Height = num;
            }
        }
    }

    [RelayCommand]
    private async Task LoadWebView2()
    {
        var result = await WebView2Helper.GetEnvironment();
        _webView2 = new WebView2();
        _webView2.Loaded += WebView2Loaded;
        await _webView2.EnsureCoreWebView2Async(result);
        _webView2.DefaultBackgroundColor = Colors.Transparent;
        WebViewGrid.Children.Insert(0, _webView2);
    }

    private async void WebView2Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not WebView2 wv) return;
        var baseDic = AppDomain.CurrentDomain.SetupInformation?.ApplicationBase;
        if (baseDic != null)
        {
            await wv.EnsureCoreWebView2Async(await WebView2Helper.GetEnvironment());
            var text = Path.Combine(baseDic, "data", "images");
            DirectoryHelper.Create(text);
            wv.CoreWebView2.SetVirtualHostNameToFolderMapping("mass.image", text,
                CoreWebView2HostResourceAccessKind.Allow);
            wv.CoreWebView2.SetVirtualHostNameToFolderMapping("mass.app", Path.Combine(baseDic, "resources", "web"),
                CoreWebView2HostResourceAccessKind.Allow);
            wv.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            wv.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
            wv.CoreWebView2.Settings.AreDevToolsEnabled = false;
            wv.CoreWebView2.Navigate("http://mass.app/index.html");
        }
    }

    private void SkinCardPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe) AnimateSkinCardScale(fe, 1.04, 250u);
    }

    private void SkinCardPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe) AnimateSkinCardScale(fe, 1.0, 350u);
    }

    private static void AnimateSkinCardScale(UIElement fe, double target, uint durationMs)
    {
        fe.RenderTransformOrigin = new Point(0.5, 0.5);
        if (fe.RenderTransform is not ScaleTransform scaleTransform)
        {
            scaleTransform = new ScaleTransform
            {
                ScaleX = 1.0,
                ScaleY = 1.0
            };
            fe.RenderTransform = scaleTransform;
        }

        var timeSpan = TimeSpan.FromMilliseconds((int)durationMs);
        var easingFunction = new QuadraticEase
        {
            EasingMode = EasingMode.EaseOut
        };
        Storyboard storyboard = new();
        var doubleAnimation = new DoubleAnimation
        {
            To = target,
            Duration = timeSpan,
            EasingFunction = easingFunction,
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(doubleAnimation, scaleTransform);
        Storyboard.SetTargetProperty(doubleAnimation, "ScaleX");
        var doubleAnimation2 = new DoubleAnimation
        {
            To = target,
            Duration = timeSpan,
            EasingFunction = easingFunction,
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(doubleAnimation2, scaleTransform);
        Storyboard.SetTargetProperty(doubleAnimation2, "ScaleY");
        storyboard.Children.Add(doubleAnimation);
        storyboard.Children.Add(doubleAnimation2);
        storyboard.Begin();
    }

    private void GameCardTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is DesktopGameCard desktopGameCard && DataContext is DesktopViewModel desktopViewModel)
        {
            ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("gameImage", desktopGameCard.GameImage)
                .Configuration = new GravityConnectedAnimationConfiguration();
            desktopViewModel.LoadGameConfigurationCommand.Execute(desktopGameCard.GameModelData);
            desktopViewModel.SelectGameCommand.Execute(desktopGameCard.GameModelData);
            WeakReferenceMessenger.Default.Send(new NavigationMessage(typeof(DesktopCharacters)));
        }
    }
}
