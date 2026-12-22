namespace Mass.Domain.Entities.Mass;

public class EntityMassProduct
{
    public required string Code { get; set; }

    public required string Name { get; set; }

    public required string DisplayName { get; set; }

    public required string Description { get; set; }

    public required int Price { get; set; }
}
