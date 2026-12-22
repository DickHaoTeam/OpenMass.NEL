namespace Mass.Domain.Entities.Mass;

public class EntityMassReferralProduct
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int Price { get; set; }

    public int RequiredPoints { get; set; }
}
