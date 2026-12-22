using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.RentalGame;

public class EntityRentalGameItem : IDesktopGame
{
    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("server_name")]
    public string ServerName { get; set; } = string.Empty;

    [JsonPropertyName("visibility")]
    public EnumVisibilityStatus Visibility { get; set; }

    [JsonConverter(typeof(StringBoolConverter))]
    [JsonPropertyName("has_pwd")]
    public bool HasPassword { get; set; }

    [JsonPropertyName("server_type")]
    public string ServerType { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public EnumServerStatus Status { get; set; }

    [JsonPropertyName("capacity")]
    public int MaxCount { get; set; }

    [JsonPropertyName("mc_version")]
    public string McVersion { get; set; } = string.Empty;

    [JsonPropertyName("owner_id")]
    public long OwnerId { get; set; }

    [JsonPropertyName("player_count")]
    public int PlayerCount { get; set; }

    [JsonConverter(typeof(SingleOrArrayConverter<string>))]
    [JsonPropertyName("image_url")]
    public List<string> ImageUrls { get; set; } = [];

    [JsonPropertyName("world_id")]
    public string WorldId { get; set; } = string.Empty;

    [JsonPropertyName("min_level")]
    public string MinLevel { get; set; } = string.Empty;

    [JsonPropertyName("pvp")]
    public bool IsPvpEnabled { get; set; }

    [JsonPropertyName("like_num")]
    public int LikeCount { get; set; }

    [JsonPropertyName("icon_index")]
    public uint IconIndex { get; set; }

    [JsonPropertyName("offset")]
    public string? Offset { get; set; }

    [JsonIgnore]
    public EnumGameVersion GameVersion { get; set; } = EnumGameVersion.V_1_12_2;

    [JsonIgnore]
    public EnumGameType GameType { get; set; } = EnumGameType.ServerGame;

    [JsonIgnore]
    public string ImageUrl
    {
        get
        {
            return ImageUrls.First();
        }
        set
        {
        }
    }

    [JsonIgnore]
    public string Author
    {
        get
        {
            return OwnerId.ToString();
        }
        set
        {
        }
    }

    [JsonIgnore]
    public string Description { get; set; } = string.Empty;
}
