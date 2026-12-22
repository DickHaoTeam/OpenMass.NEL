namespace Mass.Domain.Entities.Mass;

public class EntityMassHtml
{
    public required string Title { get; set; }

    public required string Html { get; set; }

    public required double Width { get; set; }

    public required double Height { get; set; }

    public required EntityMassButton? PrimaryButton { get; set; }

    public required EntityMassButton? SecondaryButton { get; set; }

    public required EntityMassButton CloseButton { get; set; }
}
