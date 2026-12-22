using System;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Controls;

public sealed class NotificationRequest
{
    public string Title { get; init; } = string.Empty;

    public string? Message { get; init; }

    public InfoBarSeverity Severity { get; init; }

    public TimeSpan Duration { get; init; } = TimeSpan.FromSeconds(3.0);

    public string? ActionText { get; init; }

    public Action? ActionCallback { get; init; }
}
