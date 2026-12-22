using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Team;

public class RemoveTeam : TeamActionBase
{
    public RemoveTeam(EnumProtocolVersion version)
    {
    }

    public override void Read(IByteBuffer buffer)
    {
    }

    public override void Write(IByteBuffer buffer)
    {
    }
}
