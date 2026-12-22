using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Event;
using Mass.Application.Services;
using Mass.WinUI.Localization;
using Mass.WinUI.Models;
using Mass.WinUI.Models.Messages;

namespace Mass.WinUI.Managers;

public static partial class ChatManager
{
    public static readonly ObservableCollection<ChatModel> Chats = [];

    public static void OnChat(EventIrcMessage message) => DispatcherAdd(
        message.UserName == MassService.Instance.User?.Name ? (byte)1 : (byte)0, message.UserName, message.Message);

    public static void OnSystemChat(EventIrcSystemMessage message) => DispatcherAdd(0,
        LocalizationSource.Instance["ChatManager_SystemMessage"], message.Message);

    [GeneratedRegex("§[0-9a-zA-Z]")]
    private static partial Regex MinecraftFormatRegex();

    private static void DispatcherAdd(byte isMyself, object name, object message)
    {
        var isMyself2 = isMyself != 0;
        var message2 = (string)message;
        var name2 = (string)name;
        DispatcherManager.DispatcherRun(() =>
        {
            Chats.Add(new ChatModel
            {
                IsMyself = isMyself2,
                Message = MinecraftFormatRegex().Replace(message2, string.Empty),
                Name = name2
            });
            WeakReferenceMessenger.Default.Send(new ChatMessage());
        });
    }
}
