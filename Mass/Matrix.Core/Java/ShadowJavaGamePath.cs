using System;
using System.IO;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Game.Launcher.Paths;

namespace Matrix.Core.Java;

public class ShadowJavaGamePath
{
    public readonly string Cache;

    public readonly string ComponentCache;

    public readonly string Ext;

    public readonly string Game;

    public readonly string GameBaseMd5;

    public readonly string GameCache;

    public readonly string GameCoreLibs;

    public readonly string GameVersionMd5;

    public readonly string HeadlessJavaExe;

    public readonly string Java;

    public readonly string JavaBin;

    public readonly string JavaExe;

    public readonly string JavaTarget;

    public readonly string JavaUrl;

    public readonly string JavaZip;

    public readonly MinecraftPath Minecraft;
    public readonly string Root;

    public readonly string Temp;

    public ShadowJavaGamePath(EnumGameVersion version, string root)
    {
        var path = version <= EnumGameVersion.V_1_16 ? "jre8" : version > EnumGameVersion.V_1_20 ? "jdk22" : "jdk17";
        var flag = version > EnumGameVersion.V_1_20_6;
        Root = root;
        Ext = Path.Combine(root, "ext");
        Cache = Path.Combine(root, "cache");
        GameCache = Path.Combine(Cache, "game");
        ComponentCache = Path.Combine(Cache, "component");
        Game = Path.Combine(root, "Game");
        Temp = Path.Combine(root, "temp");
        Java = Path.Combine(Ext, "jre-v64-220420");
        JavaUrl = flag
            ? "https://x19.gdl.netease.com/jdk22_v64_v1.7z"
            : "https://x19.gdl.netease.com/jre-v64-220420.7z";
        JavaTarget = Path.Combine(Java, path);
        JavaBin = Path.Combine(JavaTarget, "bin");
        JavaZip = Path.Combine(Temp, flag ? "jre-v64-220420-jdk22.7z" : "jre-v64-220420.7z");
        JavaExe = Path.Combine(JavaBin, "javaw.exe");
        HeadlessJavaExe = Path.Combine(AssemblyHelper.Directory ?? Directory.GetCurrentDirectory(), "resources", "stub",
            "javaw.exe");
        GameCoreLibs = Path.Combine(Temp, $"{version}_libs");
        if (flag && !OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("NeoForge game path lookup is only supported on Windows.");
        Minecraft = new MinecraftPath(flag ? NeteaseHelper.GetNeoforgePath(root) : Path.Combine(Game, ".minecraft"),
            version);
        GameBaseMd5 = Path.Combine(Minecraft.Root, GetMd5FileName(EnumGameVersion.None));
        GameVersionMd5 = Path.Combine(Minecraft.Root, GetMd5FileName(version));
    }

    private static string GetMd5FileName(EnumGameVersion version, string suffix = "")
        => version.ToString().ToUpper() + suffix + "_Md5";
}
