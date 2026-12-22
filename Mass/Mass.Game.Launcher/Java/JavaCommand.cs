using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Desktop.Helpers;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Game.Launcher.Entities.Java;
using Mass.Game.Launcher.Paths;
using Serilog;

namespace Mass.Game.Launcher.Java;

public class JavaCommand
{
    private static ILogger Logger { get; } = Log.Logger.Category("JavaCmd");

    private MinecraftPath BaseMinecraft { get; }

    private MinecraftPath Minecraft { get; }

    private EnumGameVersion Version { get; }

    private EnumGameType Type { get; }

    private string VersionName { get; }

    private string GameId { get; }

    private string Uuid { get; }

    private string Name { get; }

    private int MaxMemory { get; }

    private string Address { get; }

    private int Port { get; }

    private DesktopSession Session { get; }

    private int SocketPort { get; }

    private int RpcPort { get; }

    private bool IsFilter { get; }

    private JavaCommand(DesktopSession session, MinecraftPath baseMinecraft, MinecraftPath minecraft, EnumGameType type, EnumGameVersion version, int socketPort, int rpcPort, string gameId, string address, int port, string name, int maxMemory, bool isFilter)
    {
        Session = session;
        BaseMinecraft = baseMinecraft;
        Minecraft = minecraft;
        Type = type;
        Version = version;
        VersionName = version.GetVersionName();
        GameId = gameId;
        Uuid = UuidHelper.GetUuid(name, Convert.ToUInt32(Session.UserId));
        Name = name;
        MaxMemory = maxMemory;
        Address = address;
        Port = port;
        SocketPort = socketPort;
        RpcPort = rpcPort;
        IsFilter = isFilter;
    }

    public static string Build(DesktopSession session, MinecraftPath baseMinecraft, MinecraftPath minecraft, EnumGameType type, EnumGameVersion version, int socketPort, int rpcPort, string gameId, string address, int port, string name, int maxMemory, bool isFilter)
    {
        return new JavaCommand(session, baseMinecraft, minecraft, type, version, socketPort, rpcPort, gameId, address, port, name, maxMemory, isFilter).BuildCommand();
    }

    private string BuildCommand()
    {
        if (!File.Exists(BaseMinecraft.VersionJson))
        {
            throw new Exception("没有找到版本 Json 文件，请使用管理员运行");
        }
        var dictionary = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(BaseMinecraft.VersionJson), JsonHelper.UnsafeOptions);
        if (dictionary == null)
        {
            throw new ArgumentNullException("gameJson");
        }
        List<string> jars = BuildJars(dictionary);
        var useNew = Version is EnumGameVersion.V_1_13_2 or EnumGameVersion.V_1_14_3 or EnumGameVersion.V_1_16
            or EnumGameVersion.V_1_18 or EnumGameVersion.V_1_20 or EnumGameVersion.V_1_21 or EnumGameVersion.V_1_21_8
            || (Version - 1021010 <= (EnumGameVersion)1u);
        var text = useNew ? BuildCommandNew(dictionary, jars) : BuildCommandOld(dictionary, jars);
        Logger.Debug("Final game launch command resolved: {Command}", text);
        return text;
    }

    private void AddNativePath(StringBuilder sb)
    {
        sb.Insert(0, $"-Djava.library.path=\"{Escape(BaseMinecraft.Natives)}\" -Druntime_path=\"{Escape(BaseMinecraft.Runtime)}\" ");
    }

    private static string Escape(string path)
 => path.Replace("\\", "\\\\");

    private string GetUserPropertiesEx()
    {
        return JsonSerializer.Serialize(new EntityUserPropertiesEx
        {
            GameType = (int)Type,
            Channel = "netease",
            TimeDelta = 0,
            IsFilter = IsFilter,
            LauncherVersion = NeteaseDesktop.Instance.NeteaseVersion
        }, JsonHelper.UnsafeOptions);
    }

    private string GetUserProperties()
    {
        var entityUserProperties = new EntityUserProperties
        {
            UserId = [Convert.ToUInt64(Session.UserId), 0uL],
            GameId = [(int)Type, 0],
            LauncherPort = [RpcPort, 0],
            FilterKey = [RandomHelper.GetString(32, "abcdefghijklmnopqrstuvwxyz"), "0"],
            FilterPath = ["", "0"],
            TimeDelta = new int[2],
            LaunchVersion = [NeteaseDesktop.Instance.NeteaseVersion, "0"]
        };
        return JsonHelper.Serialize(JsonHelper.Serialize(entityUserProperties));
    }

    private List<string> BuildJars(Dictionary<string, JsonElement> cfg)
    {
        List<string> list = [];
        if (!cfg.TryGetValue("libraries", out var value) || value.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("libraries field is not legal", "libraries");
        }
        foreach (JsonElement item in value.EnumerateArray())
        {
            if (!item.TryGetProperty("name", out var value2))
            {
                continue;
            }
            var array = value2.GetString()?.Split(':');
            if (array != null && array.Length >= 3)
            {
                var text = array[0].Replace('.', '\\');
                var text2 = array[1];
                var text3 = array[2];
                if (!text2.Contains("platform"))
                {
                    var text4 = text2 + "-" + text3 + ".jar";
                    list.Add(Path.Combine(BaseMinecraft.Libraries, text, array[1], array[2], text4));
                }
            }
        }
        list.Add(BaseMinecraft.VersionJar);
        return list;
    }

    private string BuildCommandNew(Dictionary<string, JsonElement> json, List<string> jars)
    {
        var text = json.GetValueOrDefault("parameter_arguments").GetString() ?? throw new ArgumentNullException("gameArgs");
        var text2 = json.GetValueOrDefault("jvm_arguments").GetString();
        if (text2 == null)
        {
            throw new ArgumentNullException("jvmArgs");
        }
        var args = text2.Replace("-Xmx2G", string.Empty).Replace("-DlibraryDirectory=libraries", "-DlibraryDirectory=\"" + BaseMinecraft.Libraries + "\"");
        args = ReplaceClassPath(args, "-cp");
        args = ReplaceClassPath(args, "-p");
        args = ReplaceLibraryPath(args, "-Djava.library.path");
        args = ReplaceLibraryPath(args, "-Djna.tmpdir");
        args = ReplaceLibraryPath(args, "-Dorg.lwjgl.system.SharedLibraryExtractPath");
        args = ReplaceLibraryPath(args, "-Dio.netty.native.workdir");
        args += " --add-exports=cpw.mods.modlauncher/com.netease.mc.mod.network.socket=ALL-UNNAMED,heypixel";
        args += " --add-exports=cpw.mods.modlauncher/com.netease.mc.mod.network.message.reply=ALL-UNNAMED,heypixel";
        var value = text.Replace("--assetsDir assets", "--assetsDir \"" + BaseMinecraft.Assets + "\"").Replace("--gameDir .", "--gameDir \"" + Minecraft.Root + "\"").Replace("${auth_player_name}", Name)
            .Replace("${auth_uuid}", Uuid)
            .Replace("${auth_access_token}", (Version >= EnumGameVersion.V_1_18) ? "0" : RandomHelper.GetString(32, "0123456789ABCDEF"));
        StringBuilder stringBuilder = new StringBuilder().Append(" -Xmx").Append(MaxMemory).Append("M -Xmn128M ")
            .Append(args)
            .Append(' ')
            .Append(value)
            .Append(" --userProperties ")
            .Append(GetUserProperties())
            .Append(" --userPropertiesEx ")
            .Append(GetUserPropertiesEx())
            .Append(" --server ")
            .Append(Address)
            .Append(" --port ")
            .Append(Port)
            .Insert(0, $"-DlauncherControlPort={SocketPort} -DlauncherGameId={GameId} -DuserId={Session.UserId} -DToken={Session.EncryptToken} -DServer=RELEASE ");
        AddNativePath(stringBuilder);
        return stringBuilder.ToString();
    }

    private string ReplaceLibraryPath(string args, string option)
    {
        var array = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < array.Length; i++)
        {
            var array2 = array[i].Split('=');
            if (array2.Length == 2 && array2[0] == option)
            {
                var path = Path.Combine(Minecraft.Root, array2[1]);
                array[i] = $"{array2[0]}=\"{path}\"";
            }
        }
        return string.Join(' ', array);
    }

    private string ReplaceClassPath(string args, string option)
    {
        var array = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < array.Length - 1; i++)
        {
            if (array[i] == option)
            {
                var text = string.Join(";", array[i + 1].Split(';', StringSplitOptions.RemoveEmptyEntries).Select((string p) => Path.Combine(BaseMinecraft.Root, p)));
                array[i + 1] = "\"" + text + "\"";
                break;
            }
        }
        return string.Join(' ', array);
    }

    private string BuildCommandOld(Dictionary<string, JsonElement> json, List<string> jars)
    {
        StringBuilder stringBuilder = new StringBuilder().Append("-XX:HeapDumpPath=MojangTricksIntelDriversForPerformance_javaw.exe_minecraft.exe.heapdump").Append(" -Xmx").Append(MaxMemory)
            .Append("M")
            .Append(" -Xmn128M -XX:PermSize=64M -XX:MaxPermSize=128M")
            .Append(" -XX:+UseConcMarkSweepGC -XX:+CMSIncrementalMode -XX:-UseAdaptiveSizePolicy");
        AddNativePath(stringBuilder);
        stringBuilder.Append(" -cp \"");
        foreach (var jar in jars)
        {
            stringBuilder.Append(Path.Combine(BaseMinecraft.Root, jar)).Append(';');
        }
        stringBuilder.Append("\" ").Append(json["mainClass"].GetString()).Append(' ');
        var value = (json.GetValueOrDefault("minecraftArguments").GetString() ?? string.Empty).Replace("${version_name}", VersionName).Replace("${assets_root}", "\"" + BaseMinecraft.Assets + "\"").Replace("${assets_index_name}", VersionName)
            .Replace("${auth_uuid}", Uuid)
            .Replace("${auth_access_token}", RandomHelper.GetString(32, "0123456789ABCDEF"))
            .Replace("${auth_player_name}", Name)
            .Replace("${user_properties}", GetUserProperties())
            .Replace("--userType ${user_type}", string.Empty)
            .Replace("--gameDir ${game_directory}", "--gameDir \"" + Minecraft.Root + "\"")
            .Replace("--versionType ${version_type}", string.Empty);
        stringBuilder.Append(value).Append(" --server ").Append(Address)
            .Append(" --port ")
            .Append(Port)
            .Append(" --userPropertiesEx ")
            .Append(GetUserPropertiesEx())
            .Insert(0, $"-DlauncherControlPort={SocketPort} -DlauncherGameId={GameId} -DuserId={Session.UserId} -DToken={Session.EncryptToken} -DServer=RELEASE ");
        return stringBuilder.ToString();
    }
}
