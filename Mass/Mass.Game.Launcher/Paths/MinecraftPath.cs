using System.IO;
using Mass.Application.Desktop.Extensions;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Game.Launcher.Paths;

public class MinecraftPath
{
    public readonly string Root;

    public readonly string Versions;

    public readonly string Version;

    public readonly string VersionDat;

    public readonly string VersionJson;

    public readonly string VersionJar;

    public readonly string Natives;

    public readonly string GameAuthenticationDll;

    public readonly string Runtime;

    public readonly string Mods;

    public readonly string ModSettings;

    public readonly string WordV;

    public readonly string Libraries;

    public readonly string Assets;

    public readonly string Options;

    public readonly string OptionsShaders;

    public MinecraftPath(string mcPath, EnumGameVersion version)
    {
        var versionName = version.GetVersionName();
        Root = mcPath;
        Options = Path.Combine(Root, "options.txt");
        OptionsShaders = Path.Combine(Root, "optionsshaders.txt");
        Mods = Path.Combine(Root, "mods");
        Libraries = Path.Combine(Root, "libraries");
        Assets = Path.Combine(Root, "assets");
        Versions = Path.Combine(Root, "versions");
        Version = Path.Combine(Versions, versionName);
        VersionJar = Path.Combine(Version, versionName + ".jar");
        VersionDat = Path.Combine(Version, versionName + ".dat");
        VersionJson = Path.Combine(Version, versionName + ".json");
        Natives = Path.Combine(Version, (version > EnumGameVersion.V_1_20) ? "natives-windows-x86_64" : "natives");
        Runtime = Path.Combine(Natives, "runtime");
        GameAuthenticationDll = Path.Combine(Runtime, "api-ms-win-crt-utility-l1-1-1.dll");
        ModSettings = Path.Combine(Root, "modsetting.cfg");
        WordV = Path.Combine(Root, "WordV");
    }

    public override string ToString()
 => Root;
}
