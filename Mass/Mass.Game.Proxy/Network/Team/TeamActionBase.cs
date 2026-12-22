using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Team;

public abstract class TeamActionBase
{
    public string Name { get; set; } = string.Empty;

    public byte Mode { get; set; }

    public abstract void Read(IByteBuffer buffer);

    public abstract void Write(IByteBuffer buffer);
}
