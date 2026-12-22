using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Services;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models;
using Mass.WinUI.Models.Messages;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.ViewModels;

public partial class ChatViewModel : ObservableObject
{
    private ScrollView? _scroller;

    public ChatViewModel()
    {
        InputText = string.Empty;
        WeakReferenceMessenger.Default.Register(this,
            (MessageHandler<object, ChatMessage>)((_, _) => { ScrollToEnd(); }));
    }

    [ObservableProperty] public partial string InputText { get; set; }


    public ObservableCollection<ChatModel> ChatModels => ChatManager.Chats;

    [RelayCommand]
    private void ScrollViewerLoaded(ScrollView? e)
    {
        _scroller = e;
        ScrollToEnd();
    }

    [RelayCommand]
    private async Task Send()
    {
        var inputText = InputText;
        if (string.IsNullOrEmpty(inputText))
        {
            GrowlHelper.Warning(LocalizationSource.Instance["Chat_Warning_EnterMessage"]);
            return;
        }

        try
        {
            await MassIrcService.Instance.SendMessageAsync(inputText);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error sending message");
            GrowlHelper.Error(LocalizationSource.Instance["Chat_Error_SendMessage"], ex.Message);
            return;
        }

        InputText = string.Empty;
    }

    private void ScrollToEnd() => _scroller?.ScrollTo(0.0, _scroller.ScrollableHeight);
}
