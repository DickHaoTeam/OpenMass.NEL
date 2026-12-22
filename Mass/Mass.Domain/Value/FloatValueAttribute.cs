using System;

namespace Mass.Domain.Value;

[AttributeUsage(AttributeTargets.Property)]
public class FloatValueAttribute(float minValue, float maxValue, float defaultValue, string? unit = null) : Attribute
{
    public float MinValue { get; } = minValue;

    public float MaxValue { get; } = maxValue;

    public float DefaultValue { get; } = defaultValue;

    public string? Unit { get; } = unit;
}
