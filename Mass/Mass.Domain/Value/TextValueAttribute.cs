using System;

namespace Mass.Domain.Value;

[AttributeUsage(AttributeTargets.Property)]
public class TextValueAttribute(string placeHolder, string defaultValue) : Attribute
{
    public string Placeholder { get; } = placeHolder;

    public string DefaultValue { get; } = defaultValue;
}
