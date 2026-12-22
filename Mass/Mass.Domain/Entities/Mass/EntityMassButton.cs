namespace Mass.Domain.Entities.Mass;

public class EntityMassButton
{
    public required string Text { get; set; }

    public required EntityMassContent? Content { get; set; }
}
