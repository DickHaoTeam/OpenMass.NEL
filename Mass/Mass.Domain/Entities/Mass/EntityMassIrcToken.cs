using System;

namespace Mass.Domain.Entities.Mass;

public class EntityMassIrcToken
{
    public DateTime ExpiredAt { get; set; }

    public string Token { get; set; } = string.Empty;
}
