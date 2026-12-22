using System;

namespace Mass.Domain.Entities.Mass;

public class EntityMassUser
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string AuthToken { get; set; } = string.Empty;

    public string Rank { get; set; } = string.Empty;

    public string IrcRank { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime MassExpiredAt { get; set; }

    public DateTime HeypixelExpiredAt { get; set; }

    public int Balance { get; set; }

    public string? InviteCode { get; set; }
}
