using System.Collections.Generic;

namespace Mass.Application.Plugin.Core;

public class PluginHandleManager
{
    private readonly Dictionary<string, PluginHandle> _loaded = [];

    public void Load(string path)
    {
        if (!_loaded.ContainsKey(path))
        {
            var pluginHandle = new PluginHandle(path);
            pluginHandle.Load();
            _loaded.Add(path, pluginHandle);
        }
    }

    public void Unload(string path)
    {
        if (_loaded.TryGetValue(path, out var value))
        {
            value.Unload();
            _loaded.Remove(path);
        }
    }
}
