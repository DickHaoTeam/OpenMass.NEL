using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class SocialSetting
{
    [JsonPropertyName("underage_mode")]
    public bool UnderageMode { get; set; }

    [JsonPropertyName("block_strangers")]
    public bool BlockStrangers { get; set; }

    [JsonPropertyName("block_all_messages")]
    public bool BlockAllMessages { get; set; }

    [JsonPropertyName("block_reposted_and_commented")]
    public bool BlockRepostedAndCommented { get; set; }

    [JsonPropertyName("message_visibility")]
    public int MessageVisibility { get; set; }
}
