using System;
using System.IO;
using Mass.Common.Helpers;

namespace Mass.Game.Launcher.Paths;

public class GamePath
{
    public readonly string Root = AssemblyHelper.Directory ?? Directory.GetCurrentDirectory();

    public readonly string Resources;

    public readonly string Data;

    public readonly string Files;

    public readonly string Cache;

    public readonly string Game;

    public readonly string GameAuthenticationDllSource;

    public readonly string PatchMcpSource;

    public GamePath()
    {
        Resources = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "resources");
        GameAuthenticationDllSource = Path.Combine(Resources, "game", "api-ms-win-crt-utility-l1-1-1.dll");
        PatchMcpSource = Path.Combine(Resources, "game", "masspatch.mcp");
        Data = Path.Combine(Root, "data");
        Files = Path.Combine(Data, "files");
        Cache = Path.Combine(Data, "cache");
        Game = Path.Combine(Data, "game");
    }
}
