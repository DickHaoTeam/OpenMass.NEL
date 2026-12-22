using System;

namespace Mass.Application.Event;

public abstract class Event
{
    private bool _canceled;

    public bool IsCancelable()
        => this is IEventCancellable;

    public bool IsCanceled()
        => _canceled;

    public void SetCanceled(bool? cancel)
    {
        if (!IsCancelable()) throw new ArgumentException("Not cancellable");
        _canceled = cancel == true;
    }
}
