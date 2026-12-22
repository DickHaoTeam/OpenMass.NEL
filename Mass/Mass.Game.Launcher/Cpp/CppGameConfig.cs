using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class CppGameConfig
{
    [JsonPropertyName("launch_params")]
    public LaunchParams LaunchParams { get; set; }

    [JsonPropertyName("world_info")]
    public WorldInfo WorldInfo { get; set; }

    [JsonPropertyName("room_info")]
    public RoomInfo RoomInfo { get; set; }

    [JsonPropertyName("player_info")]
    public PlayerInfo PlayerInfo { get; set; }

    [JsonPropertyName("skin_info")]
    public SkinInfo SkinInfo { get; set; }

    [JsonPropertyName("anti_addiction_info")]
    public AntiAddictionInfo AntiAddictionInfo { get; set; }

    [JsonPropertyName("misc")]
    public MiscInfo Misc { get; set; }

    [JsonPropertyName("path")]
    public string Path { get; set; }

    [JsonPropertyName("web_server_url")]
    public string WebServerUrl { get; set; }

    [JsonPropertyName("core_server_url")]
    public string CoreServerUrl { get; set; }

    [JsonPropertyName("social_setting")]
    public SocialSetting SocialSetting { get; set; }

    [JsonPropertyName("vip_using_mod")]
    public List<string> VipUsingMod { get; set; }

    [JsonPropertyName("Result")]
    public ResultInfo? Result { get; set; }

    public CppGameConfig(int rpcPort, string authUrl, string configPath, string skinMd5, string skinPath, string gameId, string gameName, string address, int port, uint userId, string token, string userName)
    {
        LaunchParams = new LaunchParams();
        WorldInfo = new WorldInfo
        {
            LevelId = gameId,
            Name = gameName
        };
        RoomInfo = new RoomInfo
        {
            Ip = address,
            Port = port,
            RoomName = gameName,
            Token = token,
            ItemIds = [gameId]
        };
        PlayerInfo = new PlayerInfo
        {
            UserId = (userId | Convert.ToUInt32("80000000", 16)),
            UserName = userName,
            Urs = userId.ToString()
        };
        SkinInfo = new SkinInfo
        {
            SkinPath = skinPath,
            Md5 = skinMd5
        };
        AntiAddictionInfo = new AntiAddictionInfo();
        Misc = new MiscInfo
        {
            AuthServerUrl = authUrl,
            LauncherPort = rpcPort
        };
        Path = configPath;
        WebServerUrl = "https://x19apigatewayobt.nie.netease.com";
        CoreServerUrl = "https://x19obtcore.nie.netease.com:8443";
        SocialSetting = new SocialSetting();
        VipUsingMod = [];
    }
}
