using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using Mass.Application.Plugin;

namespace Mass.Application.Event;

public class EventBus
{
    public static readonly EventBus Instance = new();

    private readonly ConcurrentDictionary<Type, ConcurrentDictionary<int, ImmutableList<Delegate>>> _handlers = new();

    private readonly ConcurrentDictionary<IPlugin, List<(Type eventType, int priority, Delegate handler)>>
        _pluginHandlers = new();

    public void Register(IPlugin plugin)
    {
        List<(Type, int, Delegate)> list = [];
        var methods = plugin.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public);
        foreach (var methodInfo in methods)
            if (methodInfo.GetCustomAttribute<SubscribeEventAttribute>() != null)
            {
                var parameters = methodInfo.GetParameters();
                if (parameters.Length == 1)
                {
                    var parameterType = parameters[0].ParameterType;
                    var obj = Delegate.CreateDelegate(typeof(Action<>).MakeGenericType(parameterType), plugin,
                        methodInfo);
                    RegisterInternal(parameterType, 0, obj);
                    list.Add((parameterType, 0, obj));
                }
            }

        _pluginHandlers[plugin] = list;
    }

    public void Unregister(IPlugin plugin)
    {
        if (!_pluginHandlers.TryRemove(plugin, out var value)) return;
        foreach (var (eventType, priority, del) in value) UnregisterInternal(eventType, priority, del);
    }

    public void Register<T>(Action<T> action, int priority = 0) => RegisterInternal(typeof(T), priority, action);

    public void Unregister<T>(Action<T> action) => UnregisterInternal(typeof(T), 0, action);

    private void RegisterInternal(Type eventType, int priority, Delegate del)
    {
        _handlers.GetOrAdd(eventType, _ => new ConcurrentDictionary<int, ImmutableList<Delegate>>()).AddOrUpdate(
            priority, _ => [del], (_, oldList) => oldList.Contains(del) ? oldList : oldList.Add(del));
    }

    private void UnregisterInternal(Type eventType, int priority, Delegate del)
    {
        if (_handlers.TryGetValue(eventType, out var value) && value.TryGetValue(priority, out var value2))
        {
            var value3 = value2.Remove(del);
            value[priority] = value3;
        }
    }

    public bool CallBack(Event @event)
    {
        foreach (var item in EventType.GetTypeHierarchy(@event.GetType()))
        {
            if (!_handlers.TryGetValue(item, out var value)) continue;
            foreach (var item2 in value.OrderBy(k => k.Key))
                foreach (var item3 in item2.Value)
                {
                    item3.DynamicInvoke(@event);
                    if (@event.IsCanceled()) return true;
                }
        }

        return false;
    }
}
