using System.Collections.Generic;

namespace Mass.Domain.Value;

public class ExpanderValue : ConfigValue
{
    public ConfigValue? Item { get; set; }

    public bool IsExpanded { get; set; }

    public List<ConfigValue> Items { get; set; } = [];
}
