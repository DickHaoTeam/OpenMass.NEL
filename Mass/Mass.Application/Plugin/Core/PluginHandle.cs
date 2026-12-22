using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mass.Application.Event;

namespace Mass.Application.Plugin.Core;

public class PluginHandle(string path)
{
    private Assembly? _assembly;

    private readonly PluginLoadContext _context = new(path);

    public List<IPlugin> Instances { get; private set; } = [];

    public void Load()
    {
        if (_assembly == null)
        {
            _assembly = _context.LoadFromAssemblyPath();
            Instances = [.. (from t in _assembly.GetTypes()
                where typeof(IPlugin).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract
                select Activator.CreateInstance(t) as IPlugin).OfType<IPlugin>()];
            EventBus.Instance.CallBack(new EventPluginChanged(isLoading: true, _assembly, Instances));
            PluginManager.Instance.Load(Instances);
        }
    }

    public void Unload()
    {
        if (_assembly != null)
        {
            EventBus.Instance.CallBack(new EventPluginChanged(isLoading: false, _assembly, Instances));
            PluginManager.Instance.Unload(Instances);
            _context.Unload();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            _assembly = null;
        }
    }
}
