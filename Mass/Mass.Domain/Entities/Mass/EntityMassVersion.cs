using System.Collections.Generic;

namespace Mass.Domain.Entities.Mass;

public class EntityMassVersion
{
    public required string DocUrl { get; set; }

    public required string DownloadUrl { get; set; }

    public required Dictionary<string, string> Addresses { get; set; }

    public required bool EchoClientEnabled { get; set; }

    public required bool ShadowClientEnabled { get; set; }

    public required bool HeadlessShadowClientEnabled { get; set; }
}
