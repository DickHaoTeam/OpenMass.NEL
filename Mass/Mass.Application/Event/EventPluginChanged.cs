using System.Collections.Generic;
using System.Reflection;
using Mass.Application.Plugin;

namespace Mass.Application.Event;

public class EventPluginChanged(bool isLoading, Assembly assembly, List<IPlugin> plugins) : Event
{
    public readonly Assembly Assembly = assembly;
    public readonly bool IsLoading = isLoading;

    public readonly List<IPlugin> Plugins = plugins;
}
