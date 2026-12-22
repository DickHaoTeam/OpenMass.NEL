using System;
using System.Net;
using DotNetty.Common.Utilities;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Queue;
using Mass.Bedrock.Proxy.Packets.RakNet.Offline;

namespace Mass.Bedrock.Proxy.Network.RakNet;

public class RakNetClient
{
    private readonly long _guid;

    private byte _rakVersion = 8;

    public AsyncUdpClient Socket { get; }

    public RakNetSession? Session { get; private set; }

    public event Action<RakNetSession>? Connected;

    public RakNetClient()
    {
        Socket = new AsyncUdpClient();
        Socket.ReceivePacket += OnReceivePacket;
        _guid = Random.Shared.NextLong();
    }

    private void OnReceivePacket(IPEndPoint peerAddr, IRakNetPacket packet)
    {
        try
        {
            if (packet is OpenConnectionReply1 reply)
            {
                HandleOpenConnectionReply1(peerAddr, reply);
            }
            else if (packet is OpenConnectionReply2 reply2)
            {
                HandleOpenConnectionReply2(peerAddr, reply2);
            }
            else if (packet is not IncompatibleProtocolVersion incompatibleProtocolVersion)
            {
                if (Session != null)
                {
                    lock (Session)
                    {
                        Session.HandleFrameSet(peerAddr, packet);
                        return;
                    }
                }
            }
            else
            {
                BedrockProxy.Logger.Information("Incompatible protocol version. Server requested: {Version}", incompatibleProtocolVersion.ServerProtocol);
                _rakVersion = incompatibleProtocolVersion.ServerProtocol;
                BeginConnection(peerAddr);
            }
        }
        catch (Exception exception)
        {
            BedrockProxy.Logger.Error(exception, "Failed to handle RakNet packet");
        }
    }

    private void HandleOpenConnectionReply1(IPEndPoint peerAddr, OpenConnectionReply1 reply1)
    {
        Socket.Send(peerAddr, new OpenConnectionRequest2
        {
            UseSecurity = reply1.UseSecurity,
            Cookie = reply1.Cookie,
            HasChallenge = false,
            Address = peerAddr,
            Mtu = reply1.MtuSize,
            Guid = _guid
        });
    }

    private void HandleOpenConnectionReply2(IPEndPoint peerAddr, OpenConnectionReply2 reply2)
    {
        Session = new RakNetSession(Socket, peerAddr, _guid, new ReceiveQueue(), new SendQueue(reply2.Mtu));
        Session.HandshakeCompleted += OnSessionHandshakeCompleted;
        Session.HandleConnect();
    }

    private void OnSessionHandshakeCompleted(RakNetSession session)
    {
        Connected?.Invoke(session);
    }

    public void BeginConnection(IPEndPoint address)
    {
        Socket.Send(address, new OpenConnectionRequest1
        {
            ProtocolVersion = _rakVersion,
            MtuSize = 1400
        });
        Socket.Run();
    }

    public void EndConnection()
    {
        Socket.Stop();
    }
}
