using System;

namespace Mass.Domain.Value;

[AttributeUsage(AttributeTargets.Property)]
public class ListValueAttribute(string defaultValue, params string[] values) : Attribute
{
    public string DefaultValue { get; } = defaultValue;

    public string[] Values { get; } = values;
}
