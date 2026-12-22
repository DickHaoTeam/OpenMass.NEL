using Mass.WinUI.Localization;
using Mass.WinUI.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;

namespace Mass.WinUI.Controls;

public class DesktopGameCard : ButtonBase
{
    public static readonly DependencyProperty GameModelDataProperty = DependencyProperty.Register("GameModelData",
        typeof(DesktopGameModel), typeof(DesktopGameCard), new PropertyMetadata(null));

    public static readonly DependencyProperty IsSkeletonProperty = DependencyProperty.Register("IsSkeleton",
        typeof(bool), typeof(DesktopGameCard), new PropertyMetadata(false, OnIsSkeletonChanged));

    public DesktopGameCard()
    {
        DefaultStyleKey = typeof(DesktopGameCard);
    }

    public Image GameImage { get; private set; } = null!;

    public DesktopGameModel GameModelData
    {
        get => (DesktopGameModel)GetValue(GameModelDataProperty);
        set => SetValue(GameModelDataProperty, value);
    }

    public bool IsSkeleton
    {
        get => (bool)GetValue(IsSkeletonProperty);
        set => SetValue(IsSkeletonProperty, value);
    }

    private static void OnIsSkeletonChanged(object d, object e)
    {
        if (d is DesktopGameCard desktopGameCard)
        {
            var flag = (bool)((DependencyPropertyChangedEventArgs)e).NewValue;
            desktopGameCard.IsHitTestVisible = !flag;
            VisualStateManager.GoToState(desktopGameCard, flag ? "Skeleton" : "Loaded", true);
        }
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        if (!IsSkeleton && IsEnabled) VisualStateManager.GoToState(this, "PointerOver", true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        if (!IsSkeleton && IsEnabled) VisualStateManager.GoToState(this, "Normal", true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        GameImage = (GetTemplateChild("GameImage") as Image)!;
        MenuFlyout menuFlyout = new();
        menuFlyout.Opening += FlyoutOpening;
        ContextFlyout = menuFlyout;
        VisualStateManager.GoToState(this, IsSkeleton ? "Skeleton" : "Loaded", false);
    }

    private void FlyoutOpening(object? sender, object e)
    {
        if (sender is not MenuFlyout menuFlyout) return;
        menuFlyout.Items.Clear();
        if (!GameModelData.ShowMaxPlayer)
        {
            var menuFlyoutItem = new MenuFlyoutItem
            {
                Name = "Dislike",
                Text = LocalizationSource.Instance["DesktopGameCard_Button_Unfavorite"],
                Icon = new FontIcon
                {
                    Glyph = "\ue8d9"
                },
                Visibility = BoolToVisibility(GameModelData.IsLiked ? (byte)1 : (byte)0)
            };
            var menuFlyoutItem2 = new MenuFlyoutItem
            {
                Name = "Like",
                Text = LocalizationSource.Instance["DesktopGameCard_Button_Favorite"],
                Icon = new FontIcon
                {
                    Glyph = "\ue734"
                },
                Visibility = BoolToVisibility(!GameModelData.IsLiked ? (byte)1 : (byte)0)
            };
            menuFlyoutItem.Click += (_, _2) => { GameModelData.IsLiked = false; };
            menuFlyout.Items.Add(menuFlyoutItem);
            menuFlyoutItem2.Click += (_, _2) => { GameModelData.IsLiked = true; };
            menuFlyout.Items.Add(menuFlyoutItem2);
        }

        var menuFlyoutItem3 = new MenuFlyoutItem
        {
            Name = "FastStart",
            Text = LocalizationSource.Instance["DesktopGameCard_Button_FastStart"],
            Icon = new SymbolIcon(Symbol.Play)
        };
        menuFlyoutItem3.Click += (_, _2) => { _ = GameModelData.FastStart(); };
        menuFlyout.Items.Add(menuFlyoutItem3);
    }

    private static Visibility BoolToVisibility(byte value)
    {
        if (value == 0) return Visibility.Collapsed;
        return Visibility.Visible;
    }
}
