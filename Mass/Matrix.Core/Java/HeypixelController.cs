namespace Matrix.Core.Java;

public sealed class HeypixelController(ShadowJavaGame game)
{
    public bool Accepted { get; private set; }

    public void Accept(string token)
    {
        game.Rpc?.DoHeypixelAntiCheat(token);
        Accepted = true;
    }

    public void Logout()
    {
        game.Rpc?.DoHeypixelAntiCheat("logout");
        Accepted = false;
    }
}
