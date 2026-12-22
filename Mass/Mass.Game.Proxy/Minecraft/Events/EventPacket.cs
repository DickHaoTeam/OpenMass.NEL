using System;
using Mass.Application.Event;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Minecraft.Events;

public class EventPacket(Minecraft minecraft, IPacket packet) : EventMinecraft(minecraft)
{
    public IPacket Packet { get; protected set; } = packet;

    public static Event Create(IPacket packet, Minecraft minecraft)
    {
        var type = packet.GetType();
        return (Event)Activator.CreateInstance(typeof(EventPacket<>).MakeGenericType(type), minecraft, packet)!;
    }
}

public class EventPacket<T> : EventPacket, IEventCancellable where T : IPacket
{
    public EventPacket(Minecraft minecraft, T packet)
        : base(minecraft, packet)
    {
        base.Packet = packet;
        Packet = packet;
    }

    public new T Packet { get; }
}
