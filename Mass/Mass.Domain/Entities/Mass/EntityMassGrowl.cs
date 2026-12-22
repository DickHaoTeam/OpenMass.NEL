using Mass.Domain.ValueObjects;

namespace Mass.Domain.Entities.Mass;

public class EntityMassGrowl
{
    public required string Title { get; set; }

    public required string Content { get; set; }

    public required EntityMassButton? CloseButton { get; set; }

    public required EntityMassButton? ConfirmButton { get; set; }

    public required EnumMassGrowlSeverity Severity { get; set; }
}
