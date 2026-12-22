using Mass.WinUI.Localization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Helpers;

public class InfoBarDelegate(Grid infoBarHost)
{
    public void InfoBar(string text, InfoBarSeverity severity)
    {
        var item = new InfoBar
        {
            Title = LocalizationSource.Instance["Common_Label_Tip"],
            Message = text,
            Severity = severity,
            IsOpen = true,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        infoBarHost.Children.Clear();
        infoBarHost.Children.Add(item);
    }

    public void InfoBar(string text, string url, InfoBarSeverity severity)
    {
        var button = new Button
        {
            Content = LocalizationSource.Instance["Common_Label_Open"],
            HorizontalAlignment = HorizontalAlignment.Right
        };
        button.Click += (sender, args) => { _ = LauncherHelper.LaunchUriAsync(url); };
        var item = new InfoBar
        {
            Title = LocalizationSource.Instance["Common_Label_Tip"],
            Message = text,
            Severity = severity,
            IsOpen = true,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ActionButton = button
        };
        infoBarHost.Children.Clear();
        infoBarHost.Children.Add(item);
    }
}
