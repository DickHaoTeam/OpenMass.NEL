using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Mass.Application.Event;
using Mass.Application.Mobile;
using Mass.Application.Models;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet;
using Mass.Common.Extensions;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Mobile.Entities.Game;
using Serilog;

namespace Mass.Bedrock.Proxy;

public class BedrockProxy(EntityLaunchBedrockProxy args) : GameInstance
{
    public readonly string Name = args.Name;

    public readonly string GameId = args.GameId;

    public readonly EnumGameType GameType = args.GameType;

    public readonly string ServerAddress = args.ServerAddress;

    public readonly int ServerPort = args.ServerPort;

    public readonly MobileSession Session = args.Session;

    public readonly EntityPatchInfo PatchInfo = args.Session.PatchInfo;

    public static ILogger Logger { get; } = Log.Logger.Category("Proxy");

    private RakNetServer? Listener { get; set; }

    public IPEndPoint[] EndPoints { get; set; } = [];

    public int EndPointIndex { get; set; }

    public int ProxyPort { get; set; }

    public void StartListen(int port)
    {
        ProxyPort = port;
        ParseDns();
        Listener = new RakNetServer(new IPEndPoint(IPAddress.Any, port), "Mass Bedrock Proxy", ServerAddress + " │ " + Name);
        Listener.Connected += OnConnected;
        Listener.BeginListener();
        Logger.Information("Proxy started on 127.0.0.1:{Port}.", port);
    }

    private void ParseDns()
    {
        EndPointIndex = 0;
        if (!IPAddress.TryParse(ServerAddress, out var address))
        {
            EndPoints = [.. Dns.GetHostAddresses(ServerAddress).Select((IPAddress i) => new IPEndPoint(i, ServerPort))];
            if (EndPoints.Length == 0)
            {
                throw new Exception("Cannot get remote server ip address.");
            }
        }
        else
        {
            EndPoints =
            [
                new(address, ServerPort)
            ];
        }
    }

    private void OnConnected(object session)
    {
        new Connection(this, (RakNetSession)session).Connect(EndPoints[EndPointIndex]);
    }

    public override void Dispose()
    {
        Listener?.StopListener();
        GC.SuppressFinalize(this);
    }

    public static void RegisterEvents()
    {
        EventBus.Instance.Register<EventPluginChanged>(PacketManager.Instance.PluginChanged);
    }
}
