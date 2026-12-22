using System;
using Mass.WinUI.Localization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Controls;

public sealed partial class DragDropOverlay : UserControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register("Title", typeof(string),
        typeof(DragDropOverlay), new PropertyMetadata(LocalizationSource.Instance["DragDropOverlay_Label_DropHere"]));

    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register("Subtitle", typeof(string),
        typeof(DragDropOverlay), new PropertyMetadata(string.Empty));

    public DragDropOverlay()
    {
        InitializeComponent();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public void Show()
    {
        Visibility = Visibility.Visible;
        IsHitTestVisible = true;
        FadeInStoryboard.Begin();
    }

    public void Hide(Action? onCompleted = null)
    {
        FadeOutStoryboard.Completed += OnCompleted;
        FadeOutStoryboard.Begin();

        void OnCompleted(object? s, object e)
        {
            FadeOutStoryboard.Completed -= OnCompleted;
            Visibility = Visibility.Collapsed;
            IsHitTestVisible = false;
            onCompleted?.Invoke();
        }
    }
}
