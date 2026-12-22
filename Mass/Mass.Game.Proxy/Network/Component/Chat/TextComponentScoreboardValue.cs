using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Component.Chat.Values;

namespace Mass.Game.Proxy.Network.Component.Chat;

public class TextComponentScoreboardValue : TextComponent
{
    public TextComponentScoreboardValue()
        : base("score")
    {
    }

    [JsonPropertyName("score")] public ScoreboardValue Score { get; set; } = new();
}
