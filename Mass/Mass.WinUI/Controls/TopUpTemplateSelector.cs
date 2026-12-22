using Mass.WinUI.Models;
using Microsoft.UI.Xaml;

namespace Mass.WinUI.Controls;

public sealed class TopUpTemplateSelector : IElementFactory
{
    public DataTemplate? TopUpTemplate { get; set; }

    public DataTemplate? CustomTopUpTemplate { get; set; }

    public UIElement GetElement(ElementFactoryGetArgs args)
        => (UIElement)(args.Data is CustomTopUpModel ? CustomTopUpTemplate : TopUpTemplate)!.LoadContent();

    public void RecycleElement(ElementFactoryRecycleArgs args)
    {
    }
}
