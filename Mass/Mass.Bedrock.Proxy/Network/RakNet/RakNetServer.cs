using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using DotNetty.Common.Utilities;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;
using Mass.Bedrock.Proxy.Network.RakNet.Queue;
using Mass.Bedrock.Proxy.Packets.RakNet.Offline;

namespace Mass.Bedrock.Proxy.Network.RakNet;

public class RakNetServer
{
    private readonly long _guid;

    private readonly Dictionary<IPEndPoint, RakNetSession> _sessions = [];

    private readonly AsyncUdpClient _socket;

    private readonly string _motd;

    public event Action<RakNetSession>? Connected;

    public RakNetServer(IPEndPoint address, string title, string description)
    {
        _socket = new AsyncUdpClient(address);
        _socket.ReceivePacket += OnReceivePacket;
        Connected += OnConnected;
        _guid = Random.Shared.NextLong();
        _motd = $"MCPE;{title};766;1.21.51;0;1;13253860892328930865;{description};Survival;1;19132;19132;";
    }

    private void OnSessionHandshakeCompleted(RakNetSession session)
    {
        Connected?.Invoke(session);
    }

    private void OnConnected(RakNetSession session)
    {
        session.ReceivePacket += OnReceivePacket;
        session.Disconnected += RemoveSession;
    }

    private void RemoveSession(RakNetSession session)
    {
        session.ReceivePacket -= OnReceivePacket;
        IPEndPoint peerEndPoint = session.PeerEndPoint;
        lock (_sessions)
        {
            _sessions.Remove(peerEndPoint);
        }
    }

    private void OnReceivePacket(IPEndPoint address, Reliability reliability, IRakNetPacket packet)
    {
        OnReceivePacket(address, packet);
    }

    private void OnReceivePacket(IPEndPoint address, IRakNetPacket packet)
    {
        try
        {
            if (packet is OpenConnectionRequest1 request)
            {
                HandleOpenConnectionRequest1(address, request);
            }
            else if (packet is OpenConnectionRequest2 request2)
            {
                HandleOpenConnectionRequest2(address, request2);
            }
            else if (packet is UnconnectedPing ping)
            {
                HandleUnconnectedPing(address, ping);
            }
            else if (_sessions.TryGetValue(address, out var value))
            {
                value.HandleFrameSet(address, packet);
            }
        }
        catch (Exception exception)
        {
            BedrockProxy.Logger.Error(exception, "Failed to handle RakNet packet");
        }
    }

    private void HandleOpenConnectionRequest1(IPEndPoint peerAddr, OpenConnectionRequest1 request1)
    {
        _socket.Send(peerAddr, new OpenConnectionReply1
        {
            Guid = _guid,
            UseSecurity = false,
            MtuSize = 1400
        });
    }

    private void HandleUnconnectedPing(IPEndPoint peerAddr, UnconnectedPing ping)
    {
        _socket.Send(peerAddr, new UnconnectedPong
        {
            Time = ping.Time,
            Guid = ping.Guid,
            Motd = _motd
        });
    }

    private void HandleOpenConnectionRequest2(IPEndPoint peerAddr, OpenConnectionRequest2 request2)
    {
        var rakNetSession = new RakNetSession(_socket, peerAddr, _guid, new ReceiveQueue(), new SendQueue(request2.Mtu));
        rakNetSession.HandshakeCompleted += OnSessionHandshakeCompleted;
        lock (_sessions)
        {
            _sessions.Add(peerAddr, rakNetSession);
            _socket.Send(peerAddr, new OpenConnectionReply2
            {
                Guid = _guid,
                Address = peerAddr,
                Mtu = request2.Mtu,
                EncryptionEnabled = false
            });
        }
    }

    public void BeginListener()
    {
        _socket.Run();
    }

    public void StopListener()
    {
        lock (_sessions)
        {
            for (var num = _sessions.Count - 1; num >= 0; num--)
            {
                _sessions.Values.ElementAt(num).Disconnect();
            }
        }
        _socket.Stop();
    }
}
