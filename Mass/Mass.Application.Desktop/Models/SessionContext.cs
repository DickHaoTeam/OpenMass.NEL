using Mass.Application.Netease;

namespace Mass.Application.Desktop.Models;

public class SessionContext<TSession, TContext>(TSession session, TContext context) where TSession : NeteaseSession
{
    public readonly TSession Session = session;

    public readonly TContext Context = context;
}
