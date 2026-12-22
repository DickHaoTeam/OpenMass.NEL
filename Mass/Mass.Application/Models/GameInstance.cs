using System;
using System.Threading;

namespace Mass.Application.Models;

public abstract class GameInstance : IDisposable
{
    private static long _id;

    public bool Complete { get; protected set; }

    public bool Failed { get; protected set; }

    public string Title { get; set; } = string.Empty;

    public string ImageUrl { get; set; } = string.Empty;

    public DateTime LaunchTime { get; } = DateTime.Now;

    public long Id { get; } = Interlocked.Increment(ref _id);

    public abstract void Dispose();
}
