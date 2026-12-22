namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

public class FmlMod(string modName, string modVersion)
{
    public string ModName = modName;

    public string ModVersion = modVersion;
}
