using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Symbol = FluentIcons.Common.Symbol;

namespace Mass.WinUI.Controls;

internal class AppNavigationViewItem : NavigationViewItem
{
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register("Symbol", typeof(Symbol),
        typeof(AppNavigationViewItem), new PropertyMetadata(null));

    public AppNavigationViewItem()
    {
        DefaultStyleKey = typeof(AppNavigationViewItem);
    }

    public Symbol Symbol
    {
        get => (Symbol)GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }
}
