using System;

namespace Mass.Domain.Entities.Mass;

public class EntityMassReferralCustomer
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime JoinedAt { get; set; }

    public int TotalCoins { get; set; }

    public int TotalPoints { get; set; }
}
