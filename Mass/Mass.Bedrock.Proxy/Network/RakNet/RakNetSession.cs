using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;
using Mass.Bedrock.Proxy.Network.RakNet.Queue;
using Mass.Bedrock.Proxy.Packets.RakNet.Acknowledge;
using Mass.Bedrock.Proxy.Packets.RakNet.Online;

namespace Mass.Bedrock.Proxy.Network.RakNet;

public class RakNetSession
{
    public readonly ReceiveQueue ReceiveQueue;

    public readonly int MaxRepingCount = 6;

    public readonly CancellationTokenSource SenderSource;

    public readonly SendQueue SendQueue;

    public Timer? PingTimer;

    public bool Connected;

    private readonly AsyncUdpClient _socket;

    private readonly long _guid;

    private int _repingCount;

    public IPEndPoint PeerEndPoint { get; }

    public event Action<RakNetSession>? Disconnected;

    public event Action<RakNetSession>? HandshakeCompleted;

    public event Action<IPEndPoint, Reliability, IRakNetPacket>? ReceivePacket;

    public RakNetSession(AsyncUdpClient socket, IPEndPoint address, long guid, ReceiveQueue receiveQueue, SendQueue sendQueue)
    {
        _socket = socket;
        PeerEndPoint = address;
        _guid = guid;
        Connected = false;
        SendQueue = sendQueue;
        ReceiveQueue = receiveQueue;
        StartPing();
        SenderSource = new CancellationTokenSource();
        _ = StartSender(SenderSource.Token);
    }

    public void HandleFrameSet(IPEndPoint peerAddr, IRakNetPacket packet)
    {
        if (!Connected)
        {
            foreach (Frame item in ReceiveQueue.Flush(peerAddr))
            {
                HandleFrame(peerAddr, item);
            }
        }
        if (packet is not Nack nack)
        {
            if (packet is Ack ack)
            {
                lock (SendQueue)
                {
                    for (var i = 0; i < ack.RecordCount; i++)
                    {
                        if (ack.Sequences[i].Start != ack.Sequences[i].End)
                        {
                            for (var num = ack.Sequences[i].Start; num <= ack.Sequences[i].End; num++)
                            {
                                SendQueue.Ack(num, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                            }
                        }
                        else
                        {
                            SendQueue.Ack(ack.Sequences[i].Start, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                        }
                    }
                    return;
                }
            }
            if (packet is not FrameSetPacket frameSetPacket)
            {
                return;
            }
            lock (ReceiveQueue)
            {
                foreach (Frame frame in frameSetPacket.Frames)
                {
                    ReceiveQueue.Insert(frame);
                    foreach (Frame item2 in ReceiveQueue.Flush(peerAddr))
                    {
                        HandleFrame(peerAddr, item2);
                    }
                }
            }
            List<AckRange> ack2 = ReceiveQueue.GetAck();
            if (ack2.Count != 0)
            {
                _socket.Send(peerAddr, new Ack
                {
                    RecordCount = (ushort)ack2.Count,
                    Sequences = ack2
                });
            }
            return;
        }
        lock (SendQueue)
        {
            for (var j = 0; j < nack.RecordCount; j++)
            {
                if (nack.Sequences[j].Start == nack.Sequences[j].End)
                {
                    SendQueue.Nack(nack.Sequences[j].Start, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                    continue;
                }
                for (var num2 = nack.Sequences[j].Start; num2 <= nack.Sequences[j].End; num2++)
                {
                    SendQueue.Nack(num2, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                }
            }
        }
    }

    private void HandleFrame(IPEndPoint address, Frame frame)
    {
        var rakNetPacket = IRakNetPacket.Read(frame.Data);
        if (rakNetPacket is ConnectedPing ping)
        {
            HandleConnectPing(ping);
        }
        else if (rakNetPacket is ConnectedPong)
        {
            _repingCount = 0;
        }
        else if (rakNetPacket is ConnectionRequest request)
        {
            HandleConnectionRequest(address, request);
        }
        else if (rakNetPacket is ConnectionRequestAccepted accepted)
        {
            HandleConnectionRequestAccepted(accepted);
        }
        else if (rakNetPacket is NewIncomingConnection)
        {
            MarkHandshakeCompleted();
        }
        else if (rakNetPacket is DisconnectionNotification)
        {
            HandleDisconnectionNotification();
        }
        else
        {
            ReceivePacket?.Invoke(address, frame.GetReliability(), rakNetPacket);
        }
    }

    private void HandleConnectPing(ConnectedPing ping)
    {
        var packet = new ConnectedPong
        {
            ClientTimestamp = ping.ClientTimestamp,
            ServerTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        lock (SendQueue)
        {
            SendQueue.Insert(Reliability.Unreliable, packet);
        }
    }

    private void HandleConnectionRequestAccepted(ConnectionRequestAccepted accepted)
    {
        if (_socket.Socket.Client.LocalEndPoint is IPEndPoint serverAddress)
        {
            var packet = new NewIncomingConnection
            {
                ServerAddress = serverAddress,
                RequestTimestamp = accepted.RequestTimestamp,
                AcceptedTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            lock (SendQueue)
            {
                SendQueue.Insert(Reliability.ReliableOrdered, packet);
            }
            MarkHandshakeCompleted();
        }
    }

    private void HandleConnectionRequest(IPEndPoint peerAddr, ConnectionRequest request)
    {
        var packet = new ConnectionRequestAccepted
        {
            ClientAddress = peerAddr,
            SystemIndex = 0,
            RequestTimestamp = request.Time,
            AcceptedTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        lock (SendQueue)
        {
            SendQueue.Insert(Reliability.ReliableOrdered, packet);
        }
    }

    private void MarkHandshakeCompleted()
    {
        if (!Connected)
        {
            Connected = true;
            HandshakeCompleted?.Invoke(this);
        }
    }

    private void HandleDisconnectionNotification()
    {
        Connected = false;
        SenderSource.Cancel();
        PingTimer?.Dispose();
        Disconnect();
        GC.Collect();
    }

    public void HandleConnect()
    {
        var packet = new ConnectionRequest
        {
            Guid = _guid,
            Time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            UseEncryption = false
        };
        lock (SendQueue)
        {
            SendQueue.Insert(Reliability.ReliableOrdered, packet);
        }
    }

    private async Task StartSender(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(16, token);
                foreach (Frame current in SendQueue.Flush(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), PeerEndPoint))
                {
                    _socket.Send(PeerEndPoint, new FrameSetPacket
                    {
                        SequenceNumber = current.SequenceNumber,
                        Frames = [current]
                    });
                }
            }
        }
        catch (TaskCanceledException)
        {
        }
    }

    private void StartPing()
    {
        PingTimer = new Timer(SendPing, null, new Random().Next(1000, 1500), new Random().Next(1000, 1500));
    }

    private void SendPing(object? obj)
    {
        if (Connected)
        {
            var packet = new ConnectedPing
            {
                ClientTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            lock (SendQueue)
            {
                SendQueue.Insert(Reliability.Unreliable, packet);
            }
            _repingCount++;
            if (_repingCount >= MaxRepingCount)
            {
                HandleDisconnectionNotification();
            }
        }
    }

    public void Disconnect()
    {
        Disconnected?.Invoke(this);
    }
}
