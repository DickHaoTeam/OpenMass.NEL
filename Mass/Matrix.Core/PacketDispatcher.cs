using System;
using System.Collections.Generic;
using Mass.Game.Proxy.Network.Packet;
using Matrix.Core.Handlers;

namespace Matrix.Core;

public class PacketDispatcher
{
    private readonly Dictionary<Type, List<Func<Connection, IPacket, bool>>> _handlers = [];

    static PacketDispatcher()
    {
        Default = new PacketDispatcher();
        Default.Register(new PingRequestHandler());
        Default.Register(new StatusRequestHandler());
        Default.Register(new HandshakeHandler());
        Default.Register(new LoginStartHandler());
        Default.Register(new LoginAcknowledgedHandler());
        Default.Register(new KnownPacksHandler());
        Default.Register(new AcknowledgeFinishConfigurationHandler());
        Default.Register(new AcknowledgeConfigurationHandler());
        Default.Register(new ChatCommandHandler());
        Default.Register(new SignedChatCommandHandler());
    }

    public static PacketDispatcher Default { get; }

    public void Register<T>(IPacketHandler<T> handler) where T : IPacket
    {
        if (!_handlers.TryGetValue(typeof(T), out var value)) value = [];
        value.Add((connection, packet) => handler.Handle(connection, (T)packet));
        _handlers[typeof(T)] = value;
    }

    public void Dispatch(Connection connection, IPacket packet)
    {
        var type = packet.GetType();
        if (!_handlers.TryGetValue(type, out var value)) return;
        using var enumerator = value.GetEnumerator();
        while (enumerator.MoveNext() && !enumerator.Current(connection, packet))
        {
        }
    }
}
