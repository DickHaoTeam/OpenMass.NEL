namespace Mass.Game.Proxy.Network;

public class Optional<T>
{
    private static readonly Optional<T> E = new();
    private readonly T _value;

    private Optional()
    {
        HasValue = false;
        _value = default!;
    }

    private Optional(T value)
    {
        HasValue = true;
        _value = value;
    }

    public bool HasValue { get; }

    public T Value
    {
        get
        {
            if (!HasValue) return default!;
            return _value;
        }
    }

    public static Optional<T> Of(T value)
        => new(value);

    public static Optional<T> Empty()
        => E;
}
