using System;

namespace Mass.Domain.Entities.Mass;

public class EntityMassHistoryOrder
{
    public required int Id { get; set; }

    public required string OrderId { get; set; }

    public required decimal Price { get; set; }

    public required bool Paid { get; set; }

    public required DateTime OrderAt { get; set; }

    public required DateTime? PayAt { get; set; }
}
