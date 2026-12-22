using Microsoft.UI.Xaml;

namespace Mass.WinUI.Models;

public class TopUpArgs : DependencyObject
{
    public static readonly DependencyProperty QuantityProperty =
        DependencyProperty.Register("Quantity", typeof(int), typeof(TopUpArgs), new PropertyMetadata(0));

    public static readonly DependencyProperty IdProperty =
        DependencyProperty.Register("Id", typeof(string), typeof(TopUpArgs), new PropertyMetadata(""));

    public int Quantity
    {
        get => (int)GetValue(QuantityProperty);
        set => SetValue(QuantityProperty, value);
    }

    public string Id
    {
        get => (string)GetValue(IdProperty);
        set => SetValue(IdProperty, value);
    }
}
