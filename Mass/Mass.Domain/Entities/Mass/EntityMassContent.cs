using Mass.Domain.ValueObjects;

namespace Mass.Domain.Entities.Mass;

public class EntityMassContent
{
    public required EnumMassContentType Type { get; set; }

    public required string Data { get; set; }
}
