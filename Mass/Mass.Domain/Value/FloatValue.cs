namespace Mass.Domain.Value;

public class FloatValue : ConfigValue
{
    public string? Unit { get; set; }

    public float Value { get; set; }

    public float Min { get; set; }

    public float Max { get; set; }
}
