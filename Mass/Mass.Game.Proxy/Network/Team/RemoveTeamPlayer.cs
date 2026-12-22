using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Team;

public class RemoveTeamPlayer(EnumProtocolVersion version) : TeamActionBase
{
    public HashSet<string> Players { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        var num = version <= EnumProtocolVersion.V1710 ? buffer.ReadShort() : buffer.ReadVarInt();
        for (var i = 0; i < num; i++) Players.Add(buffer.ReadString());
    }

    public override void Write(IByteBuffer buffer)
    {
        string[] array = [.. Players];
        if (version <= EnumProtocolVersion.V1710)
            buffer.WriteShort(array.Length);
        else
            buffer.WriteVarInt(array.Length);
        var array2 = array;
        foreach (var input in array2) buffer.WriteString(input);
    }
}
