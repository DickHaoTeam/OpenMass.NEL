namespace Mass.Bedrock.Proxy.Network.RakNet.Protocol;

public class AckRange(uint start, uint end)
{
    public uint Start { get; set; } = start;

    public uint End { get; set; } = end;
}
