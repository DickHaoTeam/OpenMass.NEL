using System;
using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Team;

public class CreateTeam(EnumProtocolVersion version) : TeamActionBase
{
    public string DisplayName { get; set; } = string.Empty;

    public string Prefix { get; set; } = string.Empty;

    public string Suffix { get; set; } = string.Empty;

    public byte FriendlyFire { get; set; }

    public HashSet<string> Players { get; set; } = [];

    public string NameTagVisibility { get; set; } = string.Empty;

    public int Color { get; set; }

    public string CollisionRule { get; set; } = string.Empty;

    public NbtTag? NbtDisplayName { get; set; }

    public NbtTag? NbtPrefix { get; set; }

    public NbtTag? NbtSuffix { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        int num;
        switch (version)
        {
            case EnumProtocolVersion.V1181:
            case EnumProtocolVersion.V1201:
                DisplayName = buffer.ReadString();
                FriendlyFire = buffer.ReadByte();
                NameTagVisibility = buffer.ReadString();
                CollisionRule = buffer.ReadString();
                Color = buffer.ReadVarInt();
                Prefix = buffer.ReadString();
                Suffix = buffer.ReadString();
                num = buffer.ReadVarInt();
                break;
            case EnumProtocolVersion.V1710:
            case EnumProtocolVersion.V189:
            case EnumProtocolVersion.V1122:
                {
                    DisplayName = buffer.ReadString();
                    Prefix = buffer.ReadString();
                    Suffix = buffer.ReadString();
                    FriendlyFire = buffer.ReadByte();
                    var enumProtocolVersion = version;
                    if (enumProtocolVersion == EnumProtocolVersion.V1710)
                    {
                        num = buffer.ReadShort();
                        break;
                    }

                    if (enumProtocolVersion == EnumProtocolVersion.V189)
                    {
                        NameTagVisibility = buffer.ReadString();
                        Color = buffer.ReadByte();
                        num = buffer.ReadVarInt();
                        break;
                    }

                    if (enumProtocolVersion != EnumProtocolVersion.V1122) throw new InvalidOperationException();
                    NameTagVisibility = buffer.ReadString();
                    CollisionRule = buffer.ReadString();
                    Color = buffer.ReadByte();
                    num = buffer.ReadVarInt();
                    break;
                }
            case EnumProtocolVersion.V1206:
                NbtDisplayName = buffer.ReadNbtTag(version);
                FriendlyFire = buffer.ReadByte();
                NameTagVisibility = buffer.ReadString();
                CollisionRule = buffer.ReadString();
                Color = buffer.ReadVarInt();
                NbtPrefix = buffer.ReadNbtTag(version);
                NbtSuffix = buffer.ReadNbtTag(version);
                num = buffer.ReadVarInt();
                break;
            default:
                throw new NotSupportedException();
        }

        for (var i = 0; i < num; i++) Players.Add(buffer.ReadString());
    }

    public override void Write(IByteBuffer buffer)
    {
        string[] array = [.. Players];
        switch (version)
        {
            case EnumProtocolVersion.V1206:
                buffer.WriteNbtTag(NbtDisplayName, version);
                buffer.WriteByte(FriendlyFire);
                buffer.WriteString(NameTagVisibility);
                buffer.WriteString(CollisionRule);
                buffer.WriteVarInt(Color);
                buffer.WriteNbtTag(NbtPrefix, version);
                buffer.WriteNbtTag(NbtSuffix, version);
                buffer.WriteVarInt(array.Length);
                break;
            case EnumProtocolVersion.V1181:
            case EnumProtocolVersion.V1201:
                buffer.WriteString(DisplayName);
                buffer.WriteByte(FriendlyFire);
                buffer.WriteString(NameTagVisibility);
                buffer.WriteString(CollisionRule);
                buffer.WriteVarInt(Color);
                buffer.WriteString(Prefix);
                buffer.WriteString(Suffix);
                buffer.WriteVarInt(array.Length);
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
                    case EnumProtocolVersion.V1710:
                        buffer.WriteShort(array.Length);
                        break;
                    case EnumProtocolVersion.V1122:
                        buffer.WriteString(NameTagVisibility);
                        buffer.WriteString(CollisionRule);
                        buffer.WriteByte(Color);
                        buffer.WriteVarInt(array.Length);
                        break;
                    case EnumProtocolVersion.V189:
                        buffer.WriteString(NameTagVisibility);
                        buffer.WriteByte(Color);
                        buffer.WriteVarInt(array.Length);
                        break;
                }
                break;
            default:
                throw new NotSupportedException();
        }

        foreach (var input in array) buffer.WriteString(input);
    }
}
