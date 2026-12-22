using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.UI;
using CommunityToolkit.WinUI.Animations;
using FluentIcons.Common;
using FluentIcons.WinUI;
using Mass.WinUI.Managers;
using Microsoft.UI.Composition;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Path = System.IO.Path;

namespace Mass.WinUI.Controls;

public sealed partial class NotificationPanel : UserControl
{
    private static readonly object _activePlayersGate = new();

    private static readonly HashSet<MediaPlayer> _activePlayers = [];

    private static NotificationPanel? _instance;

    public NotificationPanel()
    {
        InitializeComponent();
    }

    private static FontFamily SoraFont => (FontFamily)App.Current.Resources["SoraMediumMixYaHei"];

    public static void Register(NotificationPanel panel) => _instance = panel;

    public static void Show(NotificationRequest request)
    {
        if (_instance == null) return;
        if (_instance.DispatcherQueue.HasThreadAccess)
        {
            _instance.ShowCore(request);
            return;
        }

        _instance.DispatcherQueue.TryEnqueue(() => { _instance.ShowCore(request); });
    }

    private async void ShowCore(NotificationRequest req)
    {
        Grid container = new();
        ElementCompositionPreview.SetIsTranslationEnabled(container, true);
        ElementCompositionPreview.GetElementVisual(container).Opacity = 0f;
        var isDismissing = false;

        async Task DismissAsync()
        {
            if (!isDismissing && ItemsPanel.Children.Contains(container))
            {
                isDismissing = true;
                var y = container.ActualSize.Y;
                var index = ItemsPanel.Children.IndexOf(container);
                var shift = y + ItemsPanel.Spacing;
                container.MinHeight = y;
                container.MaxHeight = y;
                await AnimateExitAsync(container);
                if (index > 0)
                {
                    List<Task> list = [];
                    for (var i = 0; i < index; i++)
                    {
                        var element = ItemsPanel.Children[i];
                        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
                        var animationBuilder = AnimationBuilder.Create();
                        TimeSpan? duration = TimeSpan.FromMilliseconds(200.0);
                        list.Add(animationBuilder
                            .Translation(Axis.Y, shift, null, null, duration, null, EasingType.Sine)
                            .StartAsync(element));
                    }

                    await Task.WhenAll(list);
                }

                ItemsPanel.Children.Remove(container);
                for (var j = 0; j < ItemsPanel.Children.Count; j++)
                {
                    var uIElement = ItemsPanel.Children[j];
                    var elementVisual = ElementCompositionPreview.GetElementVisual(uIElement);
                    elementVisual.StopAnimation("Translation.Y");
                    elementVisual.Properties.InsertVector3("Translation", Vector3.Zero);
                    uIElement.Translation = Vector3.Zero;
                }
            }
        }

        var (item, action) = CreateCard(req, DismissAsync, ActualTheme);
        container.Children.Add(item);
        ItemsPanel.Children.Insert(0, container);
        action();
        PlaySound(req.Severity);
        _ = AnimateEnterAsync(container);
        if (req.Duration != TimeSpan.MaxValue)
        {
            await Task.Delay(req.Duration);
            await DismissAsync();
        }
    }

    private static (UIElement card, Action startProgress) CreateCard(NotificationRequest req, Func<Task> dismiss,
        ElementTheme theme)
    {
        var flag = theme == ElementTheme.Dark;
        var color = flag
            ? Color.FromArgb(byte.MaxValue, 40, 40, 40)
            : Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
        var color2 = flag
            ? Color.FromArgb(30, byte.MaxValue, byte.MaxValue, byte.MaxValue)
            : Color.FromArgb(18, 0, 0, 0);
        var color3 = flag ? Color.FromArgb(byte.MaxValue, 242, 242, 242) : Color.FromArgb(byte.MaxValue, 20, 20, 20);
        var color4 = flag ? Color.FromArgb(byte.MaxValue, 160, 160, 160) : Color.FromArgb(byte.MaxValue, 100, 100, 100);
        var color5 = flag
            ? Color.FromArgb(30, byte.MaxValue, byte.MaxValue, byte.MaxValue)
            : Color.FromArgb(20, 0, 0, 0);
        var color6 = flag
            ? Color.FromArgb(160, byte.MaxValue, byte.MaxValue, byte.MaxValue)
            : Color.FromArgb(160, 0, 0, 0);
        var tuple = req.Severity switch
        {
            InfoBarSeverity.Warning => (Color.FromArgb(byte.MaxValue, 230, 170, 0), Icon.Warning),
            InfoBarSeverity.Success => (Color.FromArgb(byte.MaxValue, 50, 200, 100), Icon.CheckmarkCircle),
            InfoBarSeverity.Error => (Color.FromArgb(byte.MaxValue, 245, 60, 60), Icon.DismissCircle),
            _ => (Color.FromArgb(byte.MaxValue, 100, 160, 200), Icon.Info)
        };
        var item = tuple.Item1;
        var item2 = tuple.Item2;
        var border = new Border
        {
            Background = new SolidColorBrush(color),
            BorderBrush = new SolidColorBrush(color2),
            BorderThickness = new Thickness(1.0),
            CornerRadius = new CornerRadius(6.0),
            MinWidth = 260.0,
            MaxWidth = 380.0
        };
        CompositionRoundedRectangleGeometry? clipGeom = null;
        border.SizeChanged += (_, e) =>
        {
            if (clipGeom == null)
            {
                var elementVisual = ElementCompositionPreview.GetElementVisual(border);
                var compositor = elementVisual.Compositor;
                clipGeom = compositor.CreateRoundedRectangleGeometry();
                clipGeom.CornerRadius = new Vector2(6f);
                elementVisual.Clip = compositor.CreateGeometricClip(clipGeom);
            }

            clipGeom.Size = new Vector2((float)e.NewSize.Width, (float)e.NewSize.Height);
        };
        Grid grid = new();
        grid.RowDefinitions.Add(new RowDefinition
        {
            Height = GridLength.Auto
        });
        grid.RowDefinitions.Add(new RowDefinition
        {
            Height = new GridLength(3.0)
        });
        var grid2 = new Grid
        {
            ColumnSpacing = 6.0,
            Margin = new Thickness(12.0, 10.0, 8.0, 10.0)
        };
        grid2.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(1.0, GridUnitType.Star)
        });
        grid2.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = GridLength.Auto
        });
        var grid3 = new Grid
        {
            ColumnSpacing = 10.0,
            VerticalAlignment = VerticalAlignment.Center
        };
        grid3.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = GridLength.Auto
        });
        grid3.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(1.0, GridUnitType.Star)
        });
        var fluentIcon = new FluentIcon
        {
            Icon = item2,
            FontSize = 20.0,
            Foreground = new SolidColorBrush(item),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(fluentIcon, 0);
        grid3.Children.Add(fluentIcon);
        var stackPanel = new StackPanel
        {
            Spacing = 3.0,
            VerticalAlignment = VerticalAlignment.Center
        };
        stackPanel.Children.Add(new TextBlock
        {
            Text = req.Title,
            Foreground = new SolidColorBrush(color3),
            FontSize = 13.0,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = SoraFont
        });
        if (!string.IsNullOrEmpty(req.Message))
            stackPanel.Children.Add(new TextBlock
            {
                Text = req.Message,
                Foreground = new SolidColorBrush(color4),
                FontSize = 11.0,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = SoraFont
            });
        if (req.ActionText != null)
        {
            var hyperlinkButton = new HyperlinkButton
            {
                Content = req.ActionText,
                Foreground = new SolidColorBrush(item),
                Padding = new Thickness(0.0),
                FontSize = 11.0,
                FontFamily = SoraFont
            };
            hyperlinkButton.Click += async (_, _) =>
            {
                req.ActionCallback?.Invoke();
                await dismiss();
            };
            stackPanel.Children.Add(hyperlinkButton);
        }

        Grid.SetColumn(stackPanel, 1);
        grid3.Children.Add(stackPanel);
        Grid.SetColumn(grid3, 0);
        var button = new Button
        {
            Content = new FluentIcon
            {
                Icon = Icon.Dismiss,
                FontSize = 11.0,
                Foreground = new SolidColorBrush(color6)
            },
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(0.0),
            Padding = new Thickness(5.0),
            VerticalAlignment = VerticalAlignment.Top,
            CornerRadius = new CornerRadius(4.0)
        };
        button.Click += async (_, _) => { await dismiss(); };
        Grid.SetColumn(button, 1);
        grid2.Children.Add(grid3);
        grid2.Children.Add(button);
        Grid.SetRow(grid2, 0);
        grid.Children.Add(grid2);
        var item3 = () => { };
        if (req.Duration != TimeSpan.MaxValue)
        {
            var rectangle = new Rectangle
            {
                Fill = new SolidColorBrush(color5),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            Grid.SetRow(rectangle, 1);
            grid.Children.Add(rectangle);
            var rectangle2 = new Rectangle
            {
                Fill = new SolidColorBrush(Color.FromArgb(160, item.R, item.G, item.B)),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                RenderTransformOrigin = new Point(0.0, 0.5),
                RenderTransform = new ScaleTransform
                {
                    ScaleX = 1.0
                }
            };
            Grid.SetRow(rectangle2, 1);
            grid.Children.Add(rectangle2);
            Storyboard sb = new();
            var doubleAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = new Duration(req.Duration)
            };
            Storyboard.SetTarget(doubleAnimation, rectangle2);
            Storyboard.SetTargetProperty(doubleAnimation, "(UIElement.RenderTransform).(ScaleTransform.ScaleX)");
            sb.Children.Add(doubleAnimation);
            item3 = () => { sb.Begin(); };
        }

        border.Child = grid;
        return (card: border, startProgress: item3);
    }

    private static async void PlaySound(InfoBarSeverity severity)
    {
        if (!SettingsManager.Instance.NotificationSound) return;
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "sounds", severity switch
        {
            InfoBarSeverity.Warning => "warn.wav",
            InfoBarSeverity.Error => "error.wav",
            _ => "info.wav"
        });
        if (!File.Exists(path))
        {
            App.Logger.Warning("Notification sound file does not exist: {Path}", path);
            return;
        }

        var player = new MediaPlayer
        {
            Volume = 0.5,
            AudioCategory = MediaPlayerAudioCategory.SoundEffects
        };
        player.CommandManager.IsEnabled = false;
        var mediaReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        player.MediaOpened += (_, _) => { mediaReady.TrySetResult(true); };
        player.MediaFailed += (_, _) => { mediaReady.TrySetResult(false); };
        player.MediaEnded += (_, _) => { CleanupPlayer(player); };
        lock (_activePlayersGate)
        {
            _activePlayers.Add(player);
        }

        var started = false;
        try
        {
            player.Source = MediaSource.CreateFromUri(new Uri(path, UriKind.Absolute));
            if (!await mediaReady.Task.WaitAsync(TimeSpan.FromSeconds(5.0)))
            {
                App.Logger.Warning("Notification sound failed to open: {Path}", path);
                return;
            }

            player.Play();
            started = true;
        }
        catch (Exception exception)
        {
            App.Logger.Warning(exception, "Notification sound playback failed: {Path}", path);
        }
        finally
        {
            if (!started) CleanupPlayer(player);
        }
    }

    private static void CleanupPlayer(MediaPlayer player)
    {
        lock (_activePlayersGate)
        {
            if (!_activePlayers.Remove(player)) return;
        }

        try
        {
            player.Dispose();
        }
        catch (Exception exception)
        {
            App.Logger.Debug(exception, "Failed to dispose notification sound player.");
        }
    }

    private static async Task AnimateEnterAsync(UIElement element)
    {
        await AnimationBuilder.Create()
            .Opacity(1.0, null, null, TimeSpan.FromMilliseconds(220.0), null, EasingType.Sine, EasingMode.EaseOut)
            .Translation(Axis.Y, 0.0, 14.0, null, TimeSpan.FromMilliseconds(300.0), null, EasingType.Sine,
                EasingMode.EaseOut)
            .StartAsync(element);
    }

    private static async Task AnimateExitAsync(UIElement element)
    {
        await AnimationBuilder.Create()
            .Opacity(0.0, null, null, TimeSpan.FromMilliseconds(180.0), null, EasingType.Sine, EasingMode.EaseIn)
            .StartAsync(element);
    }
}
