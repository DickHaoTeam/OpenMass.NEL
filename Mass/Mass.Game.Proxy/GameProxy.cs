using System;
using System.Collections.Concurrent;
using System.Net;
using System.Threading.Tasks;
using DotNetty.Buffers;
using DotNetty.Transport.Bootstrapping;
using DotNetty.Transport.Channels;
using DotNetty.Transport.Channels.Sockets;
using Mass.Application.Desktop;
using Mass.Application.Event;
using Mass.Application.Models;
using Mass.Application.Plugin;
using Mass.Common.Extensions;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;
using Mass.Game.Proxy.Codec;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Handlers;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Listeners;
using Mass.Game.Proxy.Minecraft.Protocol;
using Mass.Game.Proxy.Minecraft.Server;
using Mass.Game.Proxy.Network.Command;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Protocols.Aely;
using Mass.Game.Proxy.Protocols.DoMcer;
using Mass.Game.Proxy.Protocols.EastLand;
using Mass.Game.Proxy.Protocols.Heypixel;
using Mass.Game.Proxy.Protocols.Hyt;
using Mass.Game.Proxy.Protocols.OhMyGod;
using Mass.Game.Proxy.Protocols.Orange;
using Serilog;

namespace Mass.Game.Proxy;

public class GameProxy(EntityLaunchGameProxy args) : GameInstance
{
    public static readonly ConcurrentDictionary<int, Minecraft.Minecraft> OnlineClients = new();

    public bool BlockIrcMessages;

    public bool IsGame = args.IsGame;

    public EntitySocks5? Socks5 = args.Socks5;

    private IChannel? _channel;

    private Connection? _connection;
    private LanServerPinger? _pinger;

    public static ILogger Logger { get; } = Log.Logger.Category("Proxy");

    public string Name { get; } = args.Name;

    public DesktopSession Session { get; } = args.Session;

    public EnumGameType GameType { get; } = args.GameType;

    public string GameId { get; } = args.GameId;

    public EnumGameVersion GameVersion { get; } = args.GameVersion;

    public string ModHashList { get; } = args.ModHashList;

    public string ServerAddress { get; } = args.ServerAddress;

    public int ServerPort { get; } = args.ServerPort;

    public string? TransferServerAddress { get; set; }

    public int TransferServerPort { get; set; }

    public SectionValue? Section { get; } = args.Value;

    private IEventLoopGroup WorkerGroup { get; } = new MultithreadEventLoopGroup();

    private IEventLoopGroup AcceptorGroup { get; } = new MultithreadEventLoopGroup();

    public string? DisplayAddress { get; set; }

    public string? ProxyAddress
    {
        get
        {
            if (ProxyPort != 0) return $"127.0.0.1:{ProxyPort}";
            return null;
        }
    }

    public int ProxyPort { get; private set; }

    public Connection? Connection
    {
        get => _connection;
        set
        {
            if (_connection != value) ConnectionChanged?.Invoke(this);
            _connection = value;
        }
    }

    public event Action<GameProxy>? ConnectionChanged;

    public async Task ListenAsync(int port)
    {
        if (_channel == null)
        {
            _channel = await new ServerBootstrap().Group(AcceptorGroup, WorkerGroup).Channel<TcpServerSocketChannel>()
                .Option(ChannelOption.TcpNodelay, true)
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
            var motd = args.GameVersion > EnumGameVersion.V_1_8_9
                ? "§o§e§lMass §f§l> §f" + (DisplayAddress ?? ServerAddress) + " §8│ §f" + Name
                : "Mass > " + (DisplayAddress ?? ServerAddress) + " │ " + Name;
            _pinger = new LanServerPinger(motd, ProxyPort, 2000);
            if (!IsGame) _ = _pinger.StartAsync();
            Logger.Information("Proxy started on 127.0.0.1:{Port}.", port);
        }
    }

    public static void RegisterEvents()
    {
        EventBus.Instance.Register<EventPluginChanged>(PacketManager.Instance.PluginChanged);
        EventBus.Instance.Register<EventPluginChanged>(ProtocolManager.PluginChanged);
        EventBus.Instance.Register<EventPluginChanged>(CommandParserManager.Instance.PluginChanged);
        EventBus.Instance.Register<EventMinecraft>(ProtocolEventBus.Instance.CallBack);
        EventBus.Instance.Register<EventConnectServer>(HeypixelProtocol.OnConnectServer);
        EventBus.Instance.Register<EventConnectServer>(EastLandProtocol.OnConnectServer);
        ProtocolManager.RegisterProtocol("4661334467366178884", typeof(HeypixelProtocol), true);
        ProtocolManager.RegisterProtocol("protocol-heypixel-redirect", typeof(HeypixelRedirectProtocol), false);
        ProtocolManager.RegisterProtocol("4634308743419409922", typeof(DoMcerProtocol), false);
        ProtocolManager.RegisterProtocol("77114517833647104", typeof(HytProtocol), false);
        ProtocolManager.RegisterProtocol("4622580075322428635", typeof(AelyProtocol), false);
        ProtocolManager.RegisterProtocol("4646072985456603598", typeof(OrangeProtocol), false);
        ProtocolManager.RegisterProtocol("4662907052731024438", typeof(OhMyGodProtocol), false);
        PluginManager.Instance.Load(new ConfigurationPacketListener());
        PluginManager.Instance.Load(new HandshakePacketListener());
        PluginManager.Instance.Load(new LoginPacketListener());
        PluginManager.Instance.Load(new PlayPacketListener());
        Logger.Debug("Proxy events have been successfully registered.");
    }

    public override void Dispose()
    {
        Connection?.Minecraft.Disconnect(TextComponent.Create("§e代理服务已关闭"));
        _pinger?.Dispose();
        _channel?.CloseAsync();
        ProxyPort = 0;
        GC.SuppressFinalize(this);
    }
}
