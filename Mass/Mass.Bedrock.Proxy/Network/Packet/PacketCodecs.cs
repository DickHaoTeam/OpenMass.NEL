namespace Mass.Bedrock.Proxy.Network.Packet;

public class PacketCodecs
{
    public readonly PacketPipeline Decoder = new();

    public readonly PacketPipeline Encoder = new();
}
