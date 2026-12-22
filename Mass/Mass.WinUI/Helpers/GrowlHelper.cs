using System;
using Mass.WinUI.Controls;
using Mass.WinUI.Localization;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Helpers;

public static class GrowlHelper
{
    public static void Warning(string title, string? message = null)
    {
        NotificationPanel.Show(new NotificationRequest
        {
            Title = title,
            Message = message,
            Severity = InfoBarSeverity.Warning
        });
    }

    public static void Info(string title, string? message = null)
    {
        NotificationPanel.Show(new NotificationRequest
        {
            Title = title,
            Message = message,
            Severity = InfoBarSeverity.Informational
        });
    }

    public static void Error(string title, string? message = null, string? url = null)
    {
        NotificationPanel.Show(new NotificationRequest
        {
            Title = title,
            Message = message,
            Severity = InfoBarSeverity.Error,
            Duration = url == null ? TimeSpan.FromSeconds(3.0) : TimeSpan.MaxValue,
            ActionText = url == null ? null : LocalizationSource.Instance["Common_Label_Open"],
            ActionCallback = url == null ? null : () => { _ = LauncherHelper.LaunchUriAsync(url); }
        });
    }

    public static void Success(string title, string? message = null)
    {
        NotificationPanel.Show(new NotificationRequest
        {
            Title = title,
            Message = message,
            Severity = InfoBarSeverity.Success
        });
    }
}
