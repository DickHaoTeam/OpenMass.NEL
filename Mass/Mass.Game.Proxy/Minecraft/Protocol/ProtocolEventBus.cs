using System;
using System.Collections.Concurrent;
using System.Reflection;
using Mass.Application.Event;
using Mass.Game.Proxy.Minecraft.Events;

namespace Mass.Game.Proxy.Minecraft.Protocol;

public class ProtocolEventBus
{
    private readonly ConcurrentDictionary<Type, ConcurrentBag<(Protocol Protocol, MethodInfo Method, Type ParamType)>>
        _handlers = new();

    public static ProtocolEventBus Instance { get; } = new();

    public void Register(Protocol protocol)
    {
        var methods = protocol.GetType()
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        foreach (var methodInfo in methods)
        {
            if (methodInfo.GetCustomAttribute<SubscribeEventAttribute>() == null) continue;
            var parameters = methodInfo.GetParameters();
            if (parameters.Length != 1) continue;
            var parameterType = parameters[0].ParameterType;
            if (typeof(EventMinecraft).IsAssignableFrom(parameterType))
                _handlers.GetOrAdd(parameterType, _ => []).Add((protocol, methodInfo, parameterType));
        }
    }

    public void Unregister(Protocol protocol) =>
        _handlers.TryRemove(protocol.GetType(), out _);

    public void CallBack(EventMinecraft @event)
    {
        Type[] array = [.. EventType.GetTypeHierarchy(@event.GetType())];
        foreach (var key in array)
        {
            if (!_handlers.TryGetValue(key, out var value)) continue;
            foreach (var item in value)
                if (Equals(@event.Minecraft, item.Item1.Minecraft))
                {
                    if (!item.Item1.ProtocolEnabled) break;
                    item.Item2.Invoke(item.Item1, [@event]);
                    if (@event.IsCanceled()) return;
                }
        }
    }

    private class Handler
    {
        public Protocol Protocol { get; set; } = null!;

        public MethodInfo Method { get; set; } = null!;

        public Type ParamType { get; set; } = null!;
    }
}
