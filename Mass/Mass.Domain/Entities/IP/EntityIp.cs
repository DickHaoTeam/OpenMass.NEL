namespace Mass.Domain.Entities.IP;

public class EntityIp
{
    public bool Status { get; set; }

    public int Code { get; set; }

    public string Msg { get; set; } = string.Empty;

    public EntityIpInfo Data { get; set; } = new();
}
