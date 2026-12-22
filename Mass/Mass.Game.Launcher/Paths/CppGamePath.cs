using System;
using System.IO;
using Mass.Game.Launcher.Cpp;

namespace Mass.Game.Launcher.Paths;

public class CppGamePath : GamePath
{
    public readonly string BedrockLauncherFile;

    public readonly string BedrockLauncher;

    public readonly string BedrockHash;

    public readonly string Bedrock;

    public readonly string GameZip;

    public readonly string BePackCache;

    public readonly string BeMain;

    public readonly string AppData;

    public readonly string GameRuntime;

    public readonly string ConfigFile;

    public readonly string ErrorLog;

    public CppGamePath(EntityLaunchCppGame args)
    {
        AppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        BeMain = Path.Combine(AppData, "MinecraftPE_Netease");
        Bedrock = Path.Combine(Game, "bedrock");
        BedrockHash = Path.Combine(Bedrock, "bedrock.md5");
        BedrockLauncher = Path.Combine(Bedrock, "x64_mc");
        BedrockLauncherFile = Path.Combine(BedrockLauncher, "Minecraft.Windows.exe");
        GameZip = Path.Combine(Files, "minecraft-win64.7z");
        BePackCache = Path.Combine(BeMain, "packcache");
        GameRuntime = Path.Combine(Game, "runtime", args.GameId, args.Name);
        ConfigFile = Path.Combine(BedrockLauncher, "mc.cfg");
        ErrorLog = Path.Combine(GameRuntime, "error.log");
    }
}
