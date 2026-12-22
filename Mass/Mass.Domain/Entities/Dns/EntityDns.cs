using System.Collections.Generic;

namespace Mass.Domain.Entities.Dns;

public class EntityDns
{
    public List<EntityDnsAnswer> Answer { get; set; } = [];
}
