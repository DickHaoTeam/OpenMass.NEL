using System;

namespace Mass.Domain.Value;

[AttributeUsage(AttributeTargets.Property)]
public class ConfigValueAttribute(ValueIcon icon, string key, string displayName, string? description = null)
    : Attribute
{
    public ValueIcon Icon { get; } = icon;

    public string Key { get; } = key;

    public string DisplayName { get; } = displayName;

    public string? Description { get; } = description;
}
