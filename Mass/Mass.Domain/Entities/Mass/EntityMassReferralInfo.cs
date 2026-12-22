using System.Collections.Generic;

namespace Mass.Domain.Entities.Mass;

public class EntityMassReferralInfo
{
    public string InviteUrl { get; set; } = string.Empty;

    public string InviteCode { get; set; } = string.Empty;

    public int TotalPoints { get; set; }

    public int CustomerCount { get; set; }

    public List<EntityMassReferralEarning> Earnings { get; set; } = [];

    public List<EntityMassReferralCustomer> Customers { get; set; } = [];
}
