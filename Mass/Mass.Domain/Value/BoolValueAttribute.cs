using System;

namespace Mass.Domain.Value;

[AttributeUsage(AttributeTargets.Property)]
public class BoolValueAttribute(bool defaultValue) : Attribute
{
    public bool DefaultValue { get; } = defaultValue;
}
