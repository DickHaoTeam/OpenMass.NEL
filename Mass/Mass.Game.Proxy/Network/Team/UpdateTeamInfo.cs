using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Team;

public class UpdateTeamInfo(EnumProtocolVersion version) : TeamActionBase
{
    public string DisplayName { get; set; } = string.Empty;

    public string Prefix { get; set; } = string.Empty;

    public string Suffix { get; set; } = string.Empty;

    public byte FriendlyFire { get; set; }

    public string NameTagVisibility { get; set; } = string.Empty;

    public int Color { get; set; }

    public string CollisionRule { get; set; } = string.Empty;

    public NbtTag? NbtDisplayName { get; set; }

    public NbtTag? NbtPrefix { get; set; }

    public NbtTag? NbtSuffix { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        switch (version)
        {
            case EnumProtocolVersion.V1710:
            case EnumProtocolVersion.V189:
            case EnumProtocolVersion.V1122:
                DisplayName = buffer.ReadString();
                Prefix = buffer.ReadString();
                Suffix = buffer.ReadString();
                FriendlyFire = buffer.ReadByte();
                switch (version)
                {
                    case EnumProtocolVersion.V1122:
                        NameTagVisibility = buffer.ReadString();
                        CollisionRule = buffer.ReadString();
                        Color = buffer.ReadByte();
                        break;
                    case EnumProtocolVersion.V189:
                        NameTagVisibility = buffer.ReadString();
                        Color = buffer.ReadByte();
                        break;
                }

                break;
            case EnumProtocolVersion.V1181:
            case EnumProtocolVersion.V1201:
                DisplayName = buffer.ReadString();
                FriendlyFire = buffer.ReadByte();
                NameTagVisibility = buffer.ReadString();
                CollisionRule = buffer.ReadString();
                Color = buffer.ReadVarInt();
                Prefix = buffer.ReadString();
                Suffix = buffer.ReadString();
                break;
            default:
                throw new NotSupportedException();
            case EnumProtocolVersion.V1206:
                NbtDisplayName = buffer.ReadNbtTag(version);
                FriendlyFire = buffer.ReadByte();
                NameTagVisibility = buffer.ReadString();
                CollisionRule = buffer.ReadString();
                Color = buffer.ReadVarInt();
                NbtPrefix = buffer.ReadNbtTag(version);
                NbtSuffix = buffer.ReadNbtTag(version);
                break;
        }
    }

    public override void Write(IByteBuffer buffer)
    {
        switch (version)
        {
            case EnumProtocolVersion.V1181:
            case EnumProtocolVersion.V1201:
                buffer.WriteString(DisplayName);
                buffer.WriteByte(FriendlyFire);
                buffer.WriteString(NameTagVisibility);
                buffer.WriteString(CollisionRule);
                buffer.WriteVarInt(Color);
                buffer.WriteString(Prefix);
                buffer.WriteString(Suffix);
                break;
            case EnumProtocolVersion.V1206:
                buffer.WriteNbtTag(NbtDisplayName, version);
                buffer.WriteByte(FriendlyFire);
                buffer.WriteString(NameTagVisibility);
                buffer.WriteString(CollisionRule);
                buffer.WriteVarInt(Color);
                buffer.WriteNbtTag(NbtPrefix, version);
                buffer.WriteNbtTag(NbtSuffix, version);
                break;
            case EnumProtocolVersion.V1710:
            case EnumProtocolVersion.V189:
            case EnumProtocolVersion.V1122:
                buffer.WriteString(DisplayName);
                buffer.WriteString(Prefix);
                buffer.WriteString(Suffix);
                buffer.WriteByte(FriendlyFire);
                switch (version)
                {
                    case EnumProtocolVersion.V189:
                        buffer.WriteString(NameTagVisibility);
                        buffer.WriteByte(Color);
                        break;
                    case EnumProtocolVersion.V1122:
                        buffer.WriteString(NameTagVisibility);
                        buffer.WriteString(CollisionRule);
                        buffer.WriteByte(Color);
                        break;
                }

                break;
            default:
                throw new NotSupportedException();
        }
    }
}
