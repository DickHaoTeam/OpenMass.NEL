using System;
using System.Threading;
using System.Threading.Tasks;
using Serilog;

namespace Mass.Application.Netease;

public abstract class NeteaseSession : IDisposable
{
    protected CancellationTokenSource? HeartbeatTokenSource;

    public abstract ILogger Logger { get; }

    public string UserId { get; }

    public string Token { get; set; }

    public bool IsOnline { get; set; }

    public NeteaseSession(string userId, string token, bool startHeartbeat)
    {
        UserId = userId;
        Token = token;
        if (startHeartbeat)
        {
            Task.Run(HeartbeatLoopAsync);
        }
    }

    public virtual void StopHeartbeat()
    {
        try
        {
            HeartbeatTokenSource?.Cancel();
        }
        catch
        {
        }
    }

    protected virtual async Task HeartbeatLoopAsync()
    {
        StopHeartbeat();
        CancellationToken token = (HeartbeatTokenSource = new CancellationTokenSource()).Token;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5.0));
        try
        {
            IsOnline = true;
            while (await timer.WaitForNextTickAsync(token))
            {
                await HeartbeatAsync();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "[{UserId}] Failed to execute heartbeat task.", UserId);
        }
        finally
        {
            IsOnline = false;
        }
    }

    protected abstract Task HeartbeatAsync();

    public virtual void Dispose()
    {
        StopHeartbeat();
        GC.SuppressFinalize(this);
    }
}
