namespace Mass.Domain.Value;

public class TextValue : ConfigValue
{
    public string Value { get; set; } = "";

    public string Placeholder { get; set; } = "";
}
