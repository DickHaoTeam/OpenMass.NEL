namespace Mass.Domain.Value;

public class IntegerValue : ConfigValue
{
    public string? Unit { get; set; }

    public int Value { get; set; }

    public int Min { get; set; }

    public int Max { get; set; }
}
