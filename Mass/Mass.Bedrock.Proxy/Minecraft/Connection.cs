using System;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Mass.Bedrock.Proxy.Network.Minecraft.Codec;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;
using Mass.Bedrock.Proxy.Network.RakNet;
using Mass.Bedrock.Proxy.Network.RakNet.Protocol;
using Mass.Bedrock.Proxy.Packets.RakNet.Online;

namespace Mass.Bedrock.Proxy.Minecraft;

public class Connection
{
    public readonly byte[] ClientSalt = RandomNumberGenerator.GetBytes(16);

    public readonly ECDsa EcDsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);

    public readonly BedrockProxy Proxy;

    public IPEndPoint ServerEndPoint { get; set; } = null!;

    public byte[] ClientX5U { get; set; } = [];

    public EnumProtocolVersion ProtocolVersion { get; set; } = EnumProtocolVersion.V_1_21_120;

    public PacketCodecs ClientCodec { get; set; } = new();

    public PacketCodecs ServerCodec { get; set; } = new();

    public RakNetSession Client { get; }

    public RakNetSession? Server { get; private set; }

    public RakNetClient NetClient { get; private set; } = null!;

    private TaskCompletionSource? Waiter { get; set; }

    public long LocalPlayerId { get; set; }

    public Connection(BedrockProxy proxy, RakNetSession client)
    {
        BedrockProxy.Logger.Debug("Client connected at {Address}.", client.PeerEndPoint);
        client.ReceivePacket += OnClientPacket;
        Proxy = proxy;
        Client = client;
    }

    public void Connect(IPEndPoint endPoint)
    {
        ServerEndPoint = endPoint;
        Waiter?.SetCanceled();
        var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        Waiter = new TaskCompletionSource();
        cancellationTokenSource.Token.Register(() =>
        {
            Waiter.TrySetException(new OperationCanceledException());
        });
        NetClient = new RakNetClient();
        NetClient.Connected += OnSessionEstablished;
        NetClient.BeginConnection(ServerEndPoint);
        WaitServerConnected();
        BedrockProxy.Logger.Debug("Connected to remote server at {ServerAddress}:{ServerPort}.", Proxy.ServerAddress, Proxy.ServerPort);
    }

    private bool WaitServerConnected()
    {
        try
        {
            Waiter?.Task.ConfigureAwait(continueOnCapturedContext: false).GetAwaiter().GetResult();
            return true;
        }
        catch (OperationCanceledException)
        {
            Proxy.EndPointIndex++;
            if (Proxy.EndPoints.Length >= Proxy.EndPointIndex)
            {
                Proxy.EndPointIndex = 0;
            }
            BedrockProxy.Logger.Debug("Remote server connected timeout.");
            return false;
        }
    }

    private void OnSessionEstablished(object session)
    {
        ((RakNetSession)session).ReceivePacket += OnServerPacket;
        Server = (RakNetSession?)session;
        Waiter?.SetResult();
    }

    private void OnServerPacket(object source, Reliability reliability, object packet)
    {
        HandlePacket(EnumPacketDirection.Clientbound, reliability, packet);
    }

    private void OnClientPacket(object source, Reliability reliability, object packet)
    {
        if (Server != null || WaitServerConnected())
        {
            HandlePacket(EnumPacketDirection.Serverbound, reliability, packet);
        }
    }

    private void HandlePacket(EnumPacketDirection direction, Reliability reliability, object packet)
    {
        if (packet is not GamePacket gamePacket)
        {
            SendPacket(direction, reliability, packet);
            return;
        }
        var codec = GetCodec(direction);
        byte[] data;
        try
        {
            data = codec.Decoder.ProcessBytes(gamePacket.Data);
        }
        catch (Exception exception)
        {
            BedrockProxy.Logger.Error(exception, "Error decoding packet.");
            return;
        }
        PacketBatchResult packetBatchResult;
        try
        {
            packetBatchResult = PacketBatchCodec.Process(direction, data, this);
        }
        catch (Exception exception2)
        {
            BedrockProxy.Logger.Error(exception2, "Error processing packet batch.");
            packetBatchResult = new PacketBatchResult
            {
                Data = data,
                HasPackets = true
            };
        }
        if (!packetBatchResult.HasPackets)
        {
            return;
        }
        try
        {
            gamePacket.Data = codec.Encoder.ProcessBytes(packetBatchResult.Data);
        }
        catch (Exception exception3)
        {
            BedrockProxy.Logger.Error(exception3, "Error encoding packet");
            return;
        }
        foreach (PacketBase afterPacket in packetBatchResult.AfterPackets)
        {
            afterPacket.After(this);
        }
        SendPacket(direction, reliability, packet);
    }

    public void SendPacket(EnumPacketDirection direction, PacketBase packet)
    {
        PacketCodecs codec = GetCodec(direction);
        var bytes = PacketBase.Write(packet);
        bytes = codec.Encoder.ProcessBytes(bytes);
        SendPacket(direction, Reliability.Reliable, new GamePacket
        {
            Data = bytes
        });
    }

    private void SendPacket(EnumPacketDirection direction, Reliability reliability, object packet)
    {
        (direction switch
        {
            EnumPacketDirection.Serverbound => Server,
            EnumPacketDirection.Clientbound => Client,
            _ => throw new ArgumentOutOfRangeException("direction"),
        })?.SendQueue.Insert(reliability, (IRakNetPacket)packet);
    }

    private PacketCodecs GetCodec(EnumPacketDirection direction)
    {
        return direction switch
        {
            EnumPacketDirection.Clientbound => ServerCodec,
            EnumPacketDirection.Serverbound => ClientCodec,
            _ => throw new ArgumentOutOfRangeException("direction"),
        };
    }

    public void EnableCompression(ushort compressionMethod)
    {
        if (compressionMethod == 2)
        {
            NetEaseCompressionState state = new();
            ServerCodec.Decoder.AddLast("decompression", new NetEaseCompressionDecoder(state));
            ServerCodec.Encoder.AddLast("compression", new NetEaseCompressionEncoder(state));
            NetEaseCompressionState state2 = new();
            ClientCodec.Decoder.AddLast("decompression", new NetEaseCompressionDecoder(state2));
            ClientCodec.Encoder.AddLast("compression", new NetEaseCompressionEncoder(state2));
        }
        else
        {
            ServerCodec.Decoder.AddLast("decompression", new CompressionDecoder());
            ClientCodec.Encoder.AddLast("compression", new CompressionEncoder());
            ClientCodec.Decoder.AddLast("decompression", new CompressionDecoder());
            ServerCodec.Encoder.AddLast("compression", new CompressionEncoder());
        }
    }

    public void EnableServerEncryption(byte[] key)
    {
        ServerCodec.Decoder.AddBefore("decompression", "encryption", new CipherDecoder(key));
        ClientCodec.Encoder.AddAfter("compression", "encryption", new CipherEncoder(key));
    }

    public void EnableClientEncryption(byte[] key)
    {
        ClientCodec.Decoder.AddBefore("decompression", "encryption", new CipherDecoder(key));
        ServerCodec.Encoder.AddAfter("compression", "encryption", new CipherEncoder(key));
    }
}
