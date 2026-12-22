using System;

namespace Mass.Domain.Value;

[AttributeUsage(AttributeTargets.Property)]
public class IntegerValueAttribute(int minValue, int maxValue, int defaultValue, string? unit = null) : Attribute
{
    public int MinValue { get; } = minValue;

    public int MaxValue { get; } = maxValue;

    public int DefaultValue { get; } = defaultValue;

    public string? Unit { get; } = unit;
}
