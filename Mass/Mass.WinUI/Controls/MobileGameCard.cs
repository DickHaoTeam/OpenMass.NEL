using Mass.WinUI.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;

namespace Mass.WinUI.Controls;

public class MobileGameCard : ButtonBase
{
    public static readonly DependencyProperty GameModelDataProperty = DependencyProperty.Register("GameModelData",
        typeof(MobileGameModel), typeof(MobileGameCard), new PropertyMetadata(null));

    public static readonly DependencyProperty IsSkeletonProperty = DependencyProperty.Register("IsSkeleton",
        typeof(bool), typeof(MobileGameCard), new PropertyMetadata(false, OnIsSkeletonChanged));

    public MobileGameCard()
    {
        DefaultStyleKey = typeof(MobileGameCard);
    }

    public Image GameImage { get; private set; } = null!;

    public MobileGameModel GameModelData
    {
        get => (MobileGameModel)GetValue(GameModelDataProperty);
        set => SetValue(GameModelDataProperty, value);
    }

    public bool IsSkeleton
    {
        get => (bool)GetValue(IsSkeletonProperty);
        set => SetValue(IsSkeletonProperty, value);
    }

    private static void OnIsSkeletonChanged(object d, object e)
    {
        if (d is MobileGameCard mobileGameCard)
        {
            var flag = (bool)((DependencyPropertyChangedEventArgs)e).NewValue;
            mobileGameCard.IsHitTestVisible = !flag;
            VisualStateManager.GoToState(mobileGameCard, flag ? "Skeleton" : "Loaded", true);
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
        VisualStateManager.GoToState(this, IsSkeleton ? "Skeleton" : "Loaded", false);
    }
}
