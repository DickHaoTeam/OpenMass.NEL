using System;

namespace Mass.Domain.Entities.Mass;

public class EntityMassReferralEarning
{
    public int Id { get; set; }

    public int Amount { get; set; }

    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
