using System;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Handshake;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Handshake;

namespace Mass.Game.Proxy.Packets.Login;

[Packet(EnumConnectionState.Login, EnumPacketDirection.Serverbound)]
[PacketAllVersion(0)]
public class ServerboundLoginStartPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string Name { get; set; } = string.Empty;

    public Guid? Uuid { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Name = buffer.ReadString(16);
        if (version < EnumProtocolVersion.V1206)
        {
            if (version >= EnumProtocolVersion.V1201 && buffer.ReadBoolean()) Uuid = buffer.ReadUuid(version);
        }
        else
        {
            Uuid = buffer.ReadUuid(version);
        }
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Name);
        if (version >= EnumProtocolVersion.V1206)
        {
            if (!Uuid.HasValue) throw new ArgumentNullException("Uuid");
            buffer.WriteUuid(Uuid.Value, version);
        }
        else if (version >= EnumProtocolVersion.V1201)
        {
            buffer.WriteBoolean(Uuid.HasValue);
            if (Uuid.HasValue) buffer.WriteUuid(Uuid.Value, version);
        }
    }

    public bool Handle(Connection connection)
    {
        if (!connection.ConnectToServer())
        {
            connection.Minecraft.Disconnect(TextComponent.Create().Text("§f未能连接到§6远程服务器\n").Text("§7请排查网络波动并尝试重新连接。")
                .Build());
            return true;
        }

        Name = connection.Minecraft.Name;
        var eventHandshakeExtraData = new EventHandshakeExtraData(connection.Minecraft, version);
        var enumProtocolVersion = version;
        string hostNameExtraData;
        if (enumProtocolVersion <= EnumProtocolVersion.V1201)
        {
            if (enumProtocolVersion > EnumProtocolVersion.V1122)
                hostNameExtraData = enumProtocolVersion > EnumProtocolVersion.V1181 ? "\0FML3\0" : "\0FML2\0";
            else
                hostNameExtraData = enumProtocolVersion > EnumProtocolVersion.V1710 ? "\0FML\0" : string.Empty;
        }
        else
        {
            hostNameExtraData = enumProtocolVersion > EnumProtocolVersion.V1206 ? "" : "\0FORGE\0";
        }

        eventHandshakeExtraData.HostNameExtraData = hostNameExtraData;
        var eventHandshakeExtraData2 = eventHandshakeExtraData;
        EventBus.Instance.CallBack(eventHandshakeExtraData2);
        connection.SendPacket(EnumPacketDirection.Serverbound,
            new ServerboundHandshakePacket(version,
                connection.Proxy.ServerAddress + eventHandshakeExtraData2.HostNameExtraData,
                (ushort)connection.Proxy.ServerPort, connection.IsTransfer ? 3 : 2)).ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully) connection.SendPacket(EnumPacketDirection.Serverbound, this);
        });
        return true;
    }
}
