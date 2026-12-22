using Windows.Graphics;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace Mass.WinUI.Helpers;

public static class WindowHelper
{
    public static void CenterOnScreen(Window window)
    {
        var windowIdFromWindow = Win32Interop.GetWindowIdFromWindow(WindowNative.GetWindowHandle(window));
        var fromWindowId = AppWindow.GetFromWindowId(windowIdFromWindow);
        var fromWindowId2 = DisplayArea.GetFromWindowId(windowIdFromWindow, DisplayAreaFallback.Nearest);
        if (fromWindowId2 is not null)
        {
            var workArea = fromWindowId2.WorkArea;
            var x = workArea.X + (workArea.Width - fromWindowId.Size.Width) / 2;
            var y = workArea.Y + (workArea.Height - fromWindowId.Size.Height) / 2;
            fromWindowId.Move(new PointInt32(x, y));
        }
    }
}
