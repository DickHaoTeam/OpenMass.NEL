using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Pages;

public sealed partial class Instance : Page
{
    public Instance()
    {
        InitializeComponent();
    }

    private void NativeProtocolHelpPointerEntered(object sender, object e)
    {
        if (ToolTipService.GetToolTip((DependencyObject)sender) is ToolTip toolTip) toolTip.IsOpen = true;
    }

    private void NativeProtocolHelpPointerExited(object sender, object e) => CloseNativeProtocolHelp(sender);

    private void NativeProtocolHelpUnloaded(object sender, object e) => CloseNativeProtocolHelp(sender);

    private static void CloseNativeProtocolHelp(object sender)
    {
        if (ToolTipService.GetToolTip((DependencyObject)sender) is ToolTip toolTip) toolTip.IsOpen = false;
    }
}
