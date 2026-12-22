namespace Mass.Domain.Entities.Mass;

public class EntityMassOrder
{
    public required string Name { get; set; }

    public required string Number { get; set; }

    public required decimal Price { get; set; }

    public required string PayUrl { get; set; }
}
