namespace Mass.Game.Proxy.Protocols.EastLand;

public class EastLandPacket
{
    public required int Id { get; set; }

    public required byte[] Data { get; set; }
}
