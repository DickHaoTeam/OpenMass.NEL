namespace Mass.Game.Proxy.Protocols.Heypixel.AntiCheat;

public class HeypixelRequestDto
{
    public required HeypixelRequest? Request { get; set; }

    public required int RequestDelay { get; set; }

    public string Context { get; set; } = string.Empty;

    public string[] Messages { get; set; } = [];

    public bool Break { get; set; }
}
