namespace Mass.Domain.Entities.Mass;

public class EntityMassShop
{
    public required EntityMassPayMethod[] PayMethods { get; set; }

    public required EntityMassProduct[] Products { get; set; }

    public required EntityMassTopUp[] TopUps { get; set; }

    public required string Description { get; set; }
}
