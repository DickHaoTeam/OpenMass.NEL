namespace Mass.Domain.Entities.Mass;

public class EntityMassTopUp
{
    public required string Name { get; set; }

    public required string DisplayName { get; set; }

    public required string Description { get; set; }

    public required decimal Price { get; set; }

    public required int Quantity { get; set; }
}
