namespace Mass.Domain.Entities.Mass;

public class EntityMassDialog
{
    public required string Title { get; set; }

    public required string Content { get; set; }

    public required EntityMassButton? PrimaryButton { get; set; }

    public required EntityMassButton? SecondaryButton { get; set; }

    public required EntityMassButton CloseButton { get; set; }
}
