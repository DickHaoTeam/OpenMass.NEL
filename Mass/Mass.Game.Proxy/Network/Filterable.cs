namespace Mass.Game.Proxy.Network;

public class Filterable<T>(T value, Optional<T> optional)
{
    public readonly Optional<T> Optional = optional;
    public readonly T Value = value;
}
