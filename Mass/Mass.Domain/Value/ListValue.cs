using System.Collections.Generic;

namespace Mass.Domain.Value;

public class ListValue : ConfigValue
{
    public IList<string> Options { get; set; } = [];

    public string Value { get; set; } = "";
}
