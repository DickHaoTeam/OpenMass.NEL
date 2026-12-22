using Mass.Domain.Entities.Mass;

namespace Mass.WinUI.Models;

public class ReferralRedeemOption
{
    public string Label { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string Tip { get; set; } = string.Empty;

    public int Price { get; set; }

    public int RequiredPoints { get; set; }

    public static ReferralRedeemOption FromEntity(EntityMassReferralProduct p)
    {
        return new ReferralRedeemOption
        {
            Label = p.Name,
            Code = p.Code,
            Tip = p.Description,
            Price = p.Price,
            RequiredPoints = p.RequiredPoints
        };
    }
}
