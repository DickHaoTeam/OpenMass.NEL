namespace Mass.Game.Proxy.Minecraft;

public class Entity
{
    public int EntityId { get; set; }

    public int EntityType { get; set; }

    public double X { get; set; }

    public double Y { get; set; }

    public double Z { get; set; }

    public float Yaw { get; set; }

    public float Pitch { get; set; }

    public bool OnGround { get; set; }

    public void SetEntityId(int entityId) => EntityId = entityId;

    public void SetOnGround(bool onGround) => OnGround = onGround;

    public void SetPosition(double x, double y, double z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public void SetAngle(float yaw, float pitch)
    {
        Yaw = yaw;
        Pitch = pitch;
    }
}
