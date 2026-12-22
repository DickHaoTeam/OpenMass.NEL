using Mass.Application.Event;
using Mass.Domain.ValueObjects;
using Matrix.Core.Events;
using Matrix.Core.Java;

namespace Matrix.Core.Managers;

public static class MatrixEventManager
{
    public static void RegisterEvents() => EventBus.Instance.Register<EventConnectionConnect>(OnConnectionConnect);

    private static void OnConnectionConnect(object @event)
    {
        var byConnection = ShadowJavaGameManager.GetByConnection(((EventConnectionConnect)@event).Connection);
        if (byConnection != null)
        {
            byConnection.ReportProgress(EnumStepPhase.Complete, ShadowJavaStep.GameWindow, 0,
                $"进程 {byConnection.ProcessId} 已挂载");
            EventBus.Instance.CallBack(new EventGameMounted(byConnection));
        }
    }
}
