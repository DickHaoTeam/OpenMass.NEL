using System.Collections.Generic;
using Mass.Application.Event;

namespace Mass.Application.Plugin;

public class PluginManager
{
    public static readonly PluginManager Instance = new();

    private readonly List<IPlugin> _loaded = [];

    public void Load(List<IPlugin> plugins)
    {
        plugins.ForEach(Load);
    }

    public void Unload(List<IPlugin> plugins)
    {
        plugins.ForEach(Unload);
    }

    public void Load(IPlugin plugin)
    {
        if (!_loaded.Contains(plugin))
        {
            EventBus.Instance.Register(plugin);
            plugin.OnEnable();
            _loaded.Add(plugin);
        }
    }

    public void Unload(IPlugin plugin)
    {
        if (_loaded.Contains(plugin))
        {
            EventBus.Instance.Unregister(plugin);
            plugin.OnDisable();
            _loaded.Remove(plugin);
        }
    }
}
