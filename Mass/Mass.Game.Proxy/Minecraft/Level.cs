using System;
using System.Collections.Concurrent;

namespace Mass.Game.Proxy.Minecraft;

public class Level : IDisposable
{
    public Level(Minecraft minecraft)
    {
    }

    public ConcurrentDictionary<int, Entity> Entities { get; } = new();

    public void Dispose()
    {
        Entities.Clear();
        GC.SuppressFinalize(this);
    }
}
