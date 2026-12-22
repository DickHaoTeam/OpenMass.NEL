using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Mass.Domain.Value;

public class SectionValue : ConfigValue
{
    [SetsRequiredMembers]
    public SectionValue(string displayName)
    {
        DisplayName = displayName;
        Icon = ValueIcon.AccessTime;
    }

    public IList<ConfigValue> Items { get; set; } = [];
}
