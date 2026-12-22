using System.IO;
using Mass.Application.Desktop.Extensions;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Game.Launcher.Java;

namespace Mass.Game.Launcher.Paths;

public class JavaGamePath : GamePath
{
    public readonly string Java;

    public readonly string JavaUrl;

    public readonly string JavaTarget;

    public readonly string JavaZip;

    public readonly string JavaExe;

    public readonly string GameBase;

    public readonly string GameBaseComponents;

    public readonly string GameBaseMd5;

    public readonly MinecraftPath BaseMinecraft;

    public readonly string GameVersionMd5;

    public readonly string GameCoreLibs;

    public readonly string GameCoreLibMd5;

    public readonly string GameRuntime;

    public readonly string GameRuntimeMd5;

    public readonly string Custom;

    public readonly string CustomOptions;

    public readonly string GameCustom;

    public readonly MinecraftPath Minecraft;

    public JavaGamePath(EntityLaunchJavaGame args)
    {
        var text = ((args.GameVersion > EnumGameVersion.V_1_16) ? ((args.GameVersion > EnumGameVersion.V_1_20) ? "jdk22" : "jdk17") : "jre8");
        Java = Path.Combine(Data, "java");
        JavaUrl = ((text == "jdk22") ? "https://x19.gdl.netease.com/jdk22_v64_v1.7z" : "https://x19.gdl.netease.com/jre-v64-220420.7z");
        JavaZip = Path.Combine(Files, "jre-v64-220420" + ((text == "jdk22") ? "-jdk22" : string.Empty) + ".7z");
        JavaTarget = Path.Combine(Java, text);
        JavaExe = Path.Combine(JavaTarget, "bin", "javaw.exe");
        GameBase = Path.Combine(Game, "base");
        GameBaseComponents = Path.Combine(Game, "components");
        GameBaseMd5 = Path.Combine(GameBase, GetMd5FileName(EnumGameVersion.None));
        GameVersionMd5 = Path.Combine(GameBase, GetMd5FileName(args.GameVersion));
        GameCoreLibs = Path.Combine(Cache, $"{args.GameVersion}_libs");
        GameCoreLibMd5 = Path.Combine(GameBase, GetMd5FileName(args.GameVersion, ".lib"));
        BaseMinecraft = new MinecraftPath(Path.Combine(GameBase, ".minecraft"), args.GameVersion);
        GameRuntime = Path.Combine(Game, "runtime", args.GameId, args.Name);
        GameRuntimeMd5 = Path.Combine(GameRuntime, "game.md5");
        Minecraft = new MinecraftPath(Path.Combine(GameRuntime, ".minecraft"), args.GameVersion);
        Custom = Path.Combine(Game, "custom");
        CustomOptions = Path.Combine(Custom, "options." + args.GameVersion.GetVersionName() + ".txt");
        GameCustom = Path.Combine(Game, "custom", (args.GameType == EnumGameType.LanGame) ? Path.Combine("lan", args.GameVersion.GetVersionName()) : args.GameId);
    }

    private static string GetGameVersionNameLower(EnumGameVersion version)
 => version.GetVersionName().ToLowerInvariant();

    private static string GetMd5FileName(EnumGameVersion version, string suffix = "")
 => GetGameVersionNameLower(version) + suffix + ".md5";
}
