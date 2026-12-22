using System;
using System.Net;
using System.Threading.Tasks;
using DotNetty.Buffers;
using DotNetty.Transport.Bootstrapping;
using DotNetty.Transport.Channels;
using DotNetty.Transport.Channels.Sockets;
using Mass.Application.Event;
using Mass.Game.Proxy.Codec;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Handlers;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Protocol;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;
using OpenTl.Netty.Socks.Handlers;

namespace Mass.Game.Proxy.Minecraft;

public class Connection : IConnection, IDisposable
{
    public readonly IChannel Client;

    public readonly int Id;

    public readonly Minecraft Minecraft;

    public readonly GameProxy Proxy;
    public Protocol.Protocol? Protocol;

    private EnumConnectionState _state = EnumConnectionState.Handshake;

    public Connection(GameProxy proxy, IChannel client)
    {
        Proxy = proxy;
        Id = GetHashCode();
        Client = client;
        Minecraft = new Minecraft(this);
        Protocol = ProtocolManager.CreateProtocol(Minecraft);
    }

    public IChannel? Server { get; private set; }

    public bool IsTransfer { get; set; }

    public bool Disposed { get; private set; }

    public EnumProtocolVersion Version { get; set; } = EnumProtocolVersion.All;

    public EnumConnectionState State
    {
        get => _state;
        set
        {
            if (_state != value)
            {
                var state = _state;
                _state = value;
                EventBus.Instance.CallBack(new EventConnectionStateChange(Minecraft, state, value));
            }
        }
    }

    public bool HandlePacket(IPacket packet)
    {
        var flag = packet.Handle(this);
        var obj = EventPacket.Create(packet, Minecraft);
        if (EventBus.Instance.CallBack(obj) | flag) return true;
        return false;
    }

    public Task SendPacket(EnumPacketDirection direction, object packet)
    {
        IChannel? channel;
        if (direction == EnumPacketDirection.Serverbound)
        {
            channel = Server;
        }
        else
        {
            if (direction != EnumPacketDirection.Clientbound) throw new ArgumentOutOfRangeException("direction");
            channel = Client;
        }

        return channel?.WriteAndFlushAsync(packet) ?? Task.CompletedTask;
    }

    public void Disconnect(EnumPacketDirection direction)
    {
        (direction switch
        {
            EnumPacketDirection.Serverbound => Client,
            EnumPacketDirection.Clientbound => Server,
            _ => throw new ArgumentOutOfRangeException("direction")
        })?.CloseAsync();
        Dispose();
    }

    public void Dispose()
    {
        if (!Disposed)
        {
            Disposed = true;
            EventBus.Instance.CallBack(new EventChannelDisconnect(Minecraft));
            Minecraft.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    public bool ConnectToServer()
    {
        var success = false;
        Task.Run(async () =>
        {
            try
            {
                await ConnectToServerAsync();
                success = true;
                GameProxy.Logger.Debug("Connected to remote server at {ServerAddress}:{ServerPort}.",
                    Proxy.ServerAddress, Proxy.ServerPort);
            }
            catch (Exception exception)
            {
                GameProxy.Logger.Error(exception, "Failed to connect to remote server at {ServerAddress}:{ServerPort}.",
                    Proxy.ServerAddress, Proxy.ServerPort);
            }
        }).Wait();
        return success;
    }

    private async Task ConnectToServerAsync()
    {
        MultithreadEventLoopGroup eventLoopGroup = new();
        var bootstrap = new Bootstrap().Group(eventLoopGroup).Channel<TcpSocketChannel>()
            .Option(ChannelOption.TcpNodelay, true)
            .Option(ChannelOption.SoKeepalive, true)
            .Option(ChannelOption.Allocator, PooledByteBufferAllocator.Default)
            .Option(ChannelOption.SoSndbuf, 1048576)
            .Option(ChannelOption.SoRcvbuf, 1048576)
            .Option(ChannelOption.WriteBufferHighWaterMark, 1048576)
            .Option(ChannelOption.ConnectTimeout, TimeSpan.FromSeconds(30.0))
            .Handler(new ActionChannelInitializer<IChannel>(channel =>
            {
                var pipeline = channel.Pipeline;
                var socks = Proxy.Socks5;
                if (socks != null)
                {
                    var proxyAddress = new DnsEndPoint(socks.Address, socks.Port);
                    pipeline.AddLast("socks5",
                        socks.Account != null
                            ? new Socks5ProxyHandler(proxyAddress, socks.Account.Username, socks.Account.Password)
                            : new Socks5ProxyHandler(proxyAddress));
                }

                pipeline.AddLast("frame-decoder", new VarInt21FrameDecoder());
                pipeline.AddLast("packet-decoder", new PacketDecoder(EnumPacketDirection.Clientbound, this));
                pipeline.AddLast("handler", new ChannelHandler(EnumPacketDirection.Serverbound, this));
                pipeline.AddLast("frame-encoder", new VarInt21LengthFieldPrepender());
                pipeline.AddLast("packet-encoder", new PacketEncoder(EnumPacketDirection.Serverbound, this));
            }));
        if (IsTransfer && Proxy.TransferServerAddress == null) throw new ArgumentException("没有找到转服地址");
        var serverAddress = IsTransfer ? Proxy.TransferServerAddress : Proxy.ServerAddress;
        var port = IsTransfer ? Proxy.TransferServerPort : Proxy.ServerPort;
        var eventConnectServer = new EventConnectServer(Proxy, serverAddress!, port, IsTransfer);
        EventBus.Instance.CallBack(eventConnectServer);
        Server = await (IPAddress.TryParse(eventConnectServer.ServerAddress, out var address)
            ? bootstrap.ConnectAsync(address, eventConnectServer.Port)
            : bootstrap.ConnectAsync(eventConnectServer.ServerAddress, eventConnectServer.Port));
    }

    public void SetupCompression(int threshold)
    {
        if (Server == null) return;
        var channelHandler = Server.Pipeline.Get("decompress");
        var channelHandler2 = Server.Pipeline.Get("compress");
        if (threshold < 0)
        {
            if (channelHandler is CompressionDecoder) Server.Pipeline.Remove("decompress");
            if (channelHandler2 is CompressionEncoder) Server.Pipeline.Remove("compress");
        }
        else
        {
            if (channelHandler is not CompressionDecoder compressionDecoder)
                Server.Pipeline.AddAfter("frame-decoder", "decompress", new CompressionDecoder(threshold));
            else
                compressionDecoder.Threshold = threshold;
            if (channelHandler2 is CompressionEncoder compressionEncoder)
                compressionEncoder.Threshold = threshold;
            else
                Server.Pipeline.AddBefore("packet-encoder", "compress", new CompressionEncoder(threshold));
        }
    }

    public void SetEncryptionKey(byte[] secretKey)
    {
        if (Server != null)
        {
            Server.Pipeline.AddBefore("frame-decoder", "decrypt", new CipherDecoder(new CipherBase(false, secretKey)));
            Server.Pipeline.AddBefore("frame-encoder", "encrypt", new CipherEncoder(new CipherBase(true, secretKey)));
        }
    }
}
