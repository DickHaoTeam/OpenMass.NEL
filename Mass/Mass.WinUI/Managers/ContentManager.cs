using System;
using System.Threading.Tasks;
using Mass.Application.Services;
using Mass.Common.Helpers;
using Mass.Domain.Entities.Mass;
using Mass.Domain.ValueObjects;
using Mass.WinUI.Controls;
using Mass.WinUI.Helpers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Managers;

public static class ContentManager
{
    public static void RegisterEvents()
    {
        MassService.Instance.ResultContent += ResultContent;
        MassIrcService.Instance.ResultContent += ResultContent;
    }

    public static async Task ResultContent(EntityMassContent[] contents)
    {
        for (var i = 0; i < contents.Length; i++) await ResultContentAsync(contents[i]);
    }

    private static async Task ResultContentAsync(EntityMassContent? content)
    {
        if (content == null) return;
        switch (content.Type)
        {
            case EnumMassContentType.Async:
                var asyncContents = JsonHelper.Deserialize<EntityMassContent[]>(content.Data);
                if (asyncContents != null) _ = ResultContent(asyncContents);
                break;
            case EnumMassContentType.OpenUrl:
                _ = LauncherHelper.LaunchUriAsync(content.Data);
                break;
            case EnumMassContentType.Dialog:
                {
                    var dialogContent = JsonHelper.Deserialize<EntityMassDialog>(content.Data);
                    if (dialogContent == null) break;
                    var stackPanel = new StackPanel
                    {
                        Spacing = 12.0,
                        Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
                    };
                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = dialogContent.Content,
                        TextWrapping = TextWrapping.WrapWholeWords,
                        FontSize = 14.0,
                        Opacity = 0.8
                    });
                    var dialog = new ContentDialog
                    {
                        Title = dialogContent.Title,
                        CloseButtonText = dialogContent.CloseButton.Text,
                        SecondaryButtonText = dialogContent.SecondaryButton?.Text,
                        PrimaryButtonText = dialogContent.PrimaryButton?.Text,
                        Content = stackPanel,
                        XamlRoot = App.Current.RootElement.XamlRoot
                    };
                    dialog.CloseButtonClick += async (_, _) =>
                    {
                        await ResultContentAsync(dialogContent.CloseButton.Content);
                    };
                    dialog.PrimaryButtonClick += async (_, _) =>
                    {
                        await ResultContentAsync(dialogContent.PrimaryButton?.Content);
                    };
                    dialog.SecondaryButtonClick += async (_, _) =>
                    {
                        await ResultContentAsync(dialogContent.SecondaryButton?.Content);
                    };
                    dialog.SetTheme();
                    TaskCompletionSource<ContentDialogResult> tcs = new();
                    DispatcherManager.DispatcherRun(async () =>
                    {
                        try
                        {
                            var result = await dialog.ShowAsync();
                            tcs.SetResult(result);
                        }
                        catch (Exception exception)
                        {
                            tcs.SetException(exception);
                        }
                    });
                    await tcs.Task;
                    break;
                }
            case EnumMassContentType.Growl:
                {
                    var entityMassGrowl = JsonHelper.Deserialize<EntityMassGrowl>(content.Data);
                    if (entityMassGrowl == null) break;
                    var severity = (InfoBarSeverity)entityMassGrowl.Severity;
                    var flag = entityMassGrowl.ConfirmButton != null || entityMassGrowl.CloseButton != null;
                    var actionBtn = entityMassGrowl.ConfirmButton ?? entityMassGrowl.CloseButton;
                    NotificationPanel.Show(new NotificationRequest
                    {
                        Title = entityMassGrowl.Title,
                        Message = entityMassGrowl.Content,
                        Severity = severity,
                        Duration = flag ? TimeSpan.MaxValue : TimeSpan.FromSeconds(3.0),
                        ActionText = actionBtn?.Text,
                        ActionCallback = actionBtn == null ? null : () => { _ = ResultContentAsync(actionBtn.Content); }
                    });
                    break;
                }
            case EnumMassContentType.Html:
                {
                    var htmlContent = JsonHelper.Deserialize<EntityMassHtml>(content.Data);
                    if (htmlContent == null) break;
                    TaskCompletionSource<ContentDialogResult> tcs2 = new();
                    DispatcherManager.DispatcherRun(async () =>
                    {
                        try
                        {
                            var webView = new WebView2
                            {
                                Width = htmlContent.Width,
                                Height = htmlContent.Height
                            };
                            var dialog2 = new ContentDialog
                            {
                                Title = htmlContent.Title,
                                CloseButtonText = htmlContent.CloseButton.Text,
                                PrimaryButtonText = htmlContent.PrimaryButton?.Text,
                                SecondaryButtonText = htmlContent.SecondaryButton?.Text,
                                Content = webView,
                                XamlRoot = App.Current.RootElement.XamlRoot
                            };
                            dialog2.CloseButtonClick += async (_, _) =>
                            {
                                await ResultContentAsync(htmlContent.CloseButton.Content);
                            };
                            dialog2.PrimaryButtonClick += async (_, _) =>
                            {
                                await ResultContentAsync(htmlContent.PrimaryButton?.Content);
                            };
                            dialog2.SecondaryButtonClick += async (_, _) =>
                            {
                                await ResultContentAsync(htmlContent.SecondaryButton?.Content);
                            };
                            dialog2.SetTheme();
                            await webView.EnsureCoreWebView2Async(await WebView2Helper.GetEnvironment());
                            webView.CoreWebView2.NavigateToString(htmlContent.Html);
                            var result = await dialog2.ShowAsync();
                            tcs2.SetResult(result);
                        }
                        catch (Exception exception)
                        {
                            tcs2.SetException(exception);
                        }
                    });
                    await tcs2.Task;
                    break;
                }
        }
    }
}
