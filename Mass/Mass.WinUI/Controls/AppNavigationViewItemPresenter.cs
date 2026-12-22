using FluentIcons.Common;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Mass.WinUI.Controls;

public class AppNavigationViewItemPresenter : NavigationViewItemPresenter
{
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register("Symbol", typeof(Symbol),
        typeof(AppNavigationViewItemPresenter), new PropertyMetadata(null));

    public AppNavigationViewItemPresenter()
    {
        DefaultStyleKey = typeof(AppNavigationViewItemPresenter);
    }

    public Symbol Symbol
    {
        get => (Symbol)GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }
}
