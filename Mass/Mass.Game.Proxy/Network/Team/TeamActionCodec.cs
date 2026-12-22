using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Team;

public static class TeamActionCodec
{
    public static TeamActionBase ReadTeamAction(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var name = buffer.ReadString();
        var b = buffer.ReadByte();
        TeamActionBase teamActionBase = b switch
        {
            1 => new RemoveTeam(version),
            3 => new AddTeamPlayer(version),
            0 => new CreateTeam(version),
            2 => new UpdateTeamInfo(version),
            4 => new RemoveTeamPlayer(version),
            _ => throw new NotSupportedException()
        };
        teamActionBase.Name = name;
        teamActionBase.Mode = b;
        teamActionBase.Read(buffer);
        return teamActionBase;
    }

    public static void WriteTeamAction(this IByteBuffer buffer, TeamActionBase action)
    {
        buffer.WriteString(action.Name);
        buffer.WriteByte(action.Mode);
        action.Write(buffer);
    }
}
