using System;
using CommunityToolkit.Mvvm.Messaging;

namespace Mass.WinUI.Managers;

public static class DispatcherManager
{
    public static void DispatcherRun(Action action)
    {
        var dispatcherQueue = App.Current.Window?.DispatcherQueue;
        if (dispatcherQueue != null && !dispatcherQueue.HasThreadAccess)
            dispatcherQueue.TryEnqueue(() => { action(); });
        else
            action();
    }

    public static void DispatcherSend(object message)
    {
        DispatcherRun(() => { WeakReferenceMessenger.Default.Send(message); });
    }
}
