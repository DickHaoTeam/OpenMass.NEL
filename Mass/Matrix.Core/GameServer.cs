using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using DotNetty.Buffers;
using DotNetty.Transport.Bootstrapping;
using DotNetty.Transport.Channels;
using DotNetty.Transport.Channels.Sockets;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Codec;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Handlers;

namespace Matrix.Core;

public class GameServer
{
    private readonly MultithreadEventLoopGroup _acceptorGroup = new();

    private readonly ConcurrentDictionary<Connection, byte> _connections = new();
    private readonly MultithreadEventLoopGroup _workerGroup = new();

    private IChannel? _channel;

    public static GameServer Instance { get; } = new();

    public int ProxyPort { get; private set; }

    public ICollection<Connection> Connections => _connections.Keys;

    public static Task EnsureStartAsync()
    {
        if (Instance._channel != null) return Task.CompletedTask;
        return Instance.ListenAsync(NetHelper.GetAvailablePort());
    }

    public void AddConnection(Connection connection) => _connections.TryAdd(connection, 0);

    public void RemoveConnection(Connection connection) => _connections.TryRemove(connection, out _);

    public bool CanDoAntiCheat()
        => _connections.Keys.Any(c => !c.DoneAntiCheat);

    public bool HadJoin()
        => !_connections.IsEmpty;

    public async Task ListenAsync(int port)
    {
        if (_channel == null)
        {
            _channel = await new ServerBootstrap().Group(_acceptorGroup, _workerGroup)
                .Channel<TcpServerSocketChannel>().Option(ChannelOption.TcpNodelay, true)
                .Option(ChannelOption.SoKeepalive, true)
                .Option(ChannelOption.Allocator, PooledByteBufferAllocator.Default)
                .Option(ChannelOption.SoSndbuf, 1048576)
                .Option(ChannelOption.SoRcvbuf, 1048576)
                .Option(ChannelOption.WriteBufferHighWaterMark, 1048576)
                .Option(ChannelOption.ConnectTimeout, TimeSpan.FromSeconds(10.0))
                .ChildHandler(new ActionChannelInitializer<IChannel>(channel =>
                {
                    var pipeline = channel.Pipeline;
                    var connection = new Connection(this, channel);
                    pipeline.AddLast("frame-decoder", new VarInt21FrameDecoder());
                    pipeline.AddLast("packet-decoder", new PacketDecoder(EnumPacketDirection.Serverbound, connection));
                    pipeline.AddLast("handler", new ChannelHandler(EnumPacketDirection.Clientbound, connection));
                    pipeline.AddLast("frame-encoder", new VarInt21LengthFieldPrepender());
                    pipeline.AddLast("packet-encoder", new PacketEncoder(EnumPacketDirection.Clientbound, connection));
                }))
                .LocalAddress(IPAddress.Any, port)
                .BindAsync(port);
            ProxyPort = port;
        }
    }
}
