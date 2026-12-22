using System;
using System.IO;
using DotNetty.Buffers;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Protocols.Heypixel.Clientbound;
using Mass.Game.Proxy.Protocols.Heypixel.Serverbound;
using MsgPack;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public abstract class HeypixelPacket(HeypixelProtocol protocol)
{
    private static readonly BiDictionary<int, Type> Packets;

    static HeypixelPacket()
    {
        Packets = [];
        RegisterPacket(1, typeof(ServerboundReflectCheckPacket));
        RegisterPacket(2, typeof(ServerboundTimestampPacket));
        RegisterPacket(3, typeof(ServerboundCpsPacket));
        RegisterPacket(5, typeof(ServerboundUseItemPacket));
        RegisterPacket(101, typeof(ClientboundReflectCheckPacket));
        RegisterPacket(114, typeof(ClientboundSyncKeyPacket));
    }

    protected HeypixelProtocol Protocol { get; init; } = protocol;

    private static void RegisterPacket(int id, Type type) => Packets[id] = type;

    private static int GetId(Type type)
        => Packets[type];

    public static bool Handle(HeypixelProtocol protocol, IByteBuffer buffer)
    {
        var id = buffer.ReadInt();
        var heypixelPacket = Create(protocol, id);
        if (heypixelPacket != null)
        {
            var input = buffer.ReadAsBytes(protocol.Minecraft.Connection.Version);
            input = heypixelPacket.Decode(input);
            using var stream = new MemoryStream(input);
            var unpacker = Unpacker.Create(stream);
            heypixelPacket.Read(unpacker);
            heypixelPacket.Handle();
            return true;
        }

        return false;
    }

    private static HeypixelPacket? Create(HeypixelProtocol protocol, int id)
    {
        if (Packets.TryGetValue(id, out var packetType))
        {
            try
            {
                return (HeypixelPacket?)Activator.CreateInstance(packetType, protocol);
            }
            catch
            {
            }

            return null;
        }

        return null;
    }

    public virtual void Read(Unpacker unpacker) => throw new NotSupportedException("This packet is write only");

    public virtual void Write(Packer packer) => throw new NotSupportedException("This packet is read only");

    public virtual void Handle() => throw new NotSupportedException("This packet cannot handle");

    public virtual byte[] Encode(byte[] input)
        => input;

    public virtual byte[] Decode(byte[] input)
        => input;

    public int GetId()
        => GetId(GetType());

    public void Send()
    {
        using MemoryStream memoryStream = new();
        var packer = Packer.Create(memoryStream);
        packer.WriteUInt64((ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        Write(packer);
        var input = memoryStream.ToArray();
        input = Encode(input);
        Protocol.SendPluginMessage("heypixel:s2cevent", Unpooled.Buffer().WriteVarInt(GetId())
            .WriteVarInt(input.Length + 1)
            .WriteBytes(input));
    }
}
