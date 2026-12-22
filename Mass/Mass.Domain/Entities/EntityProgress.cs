using Mass.Domain.ValueObjects;

namespace Mass.Domain.Entities;

public record EntityProgress(EnumStepPhase Phase, int Step, int Total, int Percentage, string Message)
{
    public override string ToString()
    {
        var phase = Phase;
        if ((phase != EnumStepPhase.Error && phase != EnumStepPhase.Complete) || 1 == 0)
            return $"{Message} ({Step}/{Total}) ({Percentage}%)";
        return Message;
    }
}
