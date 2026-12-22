using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Component.Chat.Builders;
using Mass.Game.Proxy.Network.Component.Chat.Events;
using Mass.Game.Proxy.Network.Component.Chat.Serialization;
using Mass.Game.Proxy.Network.Nbt;

namespace Mass.Game.Proxy.Network.Component.Chat;

[JsonConverter(typeof(TextComponentConverter))]
public abstract class TextComponent(string type)
{
    [JsonPropertyName("type")] public string? Type { get; set; } = type;

    [JsonPropertyName("extra")] public List<TextComponent>? Extra { get; set; }

    [JsonPropertyName("color")] public string? Color { get; set; }

    [JsonPropertyName("font")] public string? Font { get; set; }

    [JsonConverter(typeof(NullableBoolAsNumberJsonConverter))]
    [JsonPropertyName("bold")]
    public bool? Bold { get; set; }

    [JsonConverter(typeof(NullableBoolAsNumberJsonConverter))]
    [JsonPropertyName("italic")]
    public bool? Italic { get; set; }

    [JsonPropertyName("underlined")]
    [JsonConverter(typeof(NullableBoolAsNumberJsonConverter))]
    public bool? Underlined { get; set; }

    [JsonPropertyName("strikethrough")]
    [JsonConverter(typeof(NullableBoolAsNumberJsonConverter))]
    public bool? Strikethrough { get; set; }

    [JsonConverter(typeof(NullableBoolAsNumberJsonConverter))]
    [JsonPropertyName("obfuscated")]
    public bool? Obfuscated { get; set; }

    [JsonPropertyName("shadow_color")]
    [JsonConverter(typeof(ShadowColorConverter))]
    public Color? ShadowColor { get; set; }

    [JsonPropertyName("insertion")] public string? Insertion { get; set; }

    [JsonConverter(typeof(ClickEventConverter))]
    [JsonPropertyName("clickEvent")]
    public ClickEvent? ClickEvent { get; set; }

    [JsonPropertyName("hoverEvent")]
    [JsonConverter(typeof(HoverEventConverter))]
    public HoverEvent? HoverEvent { get; set; }

    public static TextComponentBuilder Create()
        => new();

    public static TextComponent Create(string text)
        => Create().Text(text).Build();

    public static TextComponent? FromNbt(NbtTag? tag)
    {
        if (tag != null) return FromJson(tag.ToJson());
        return null;
    }

    public static TextComponent? FromJson(string json)
    {
        try
        {
            return ComponentSerializer.Deserialize<TextComponent>(json);
        }
        catch (Exception exception)
        {
            GameProxy.Logger.Error(exception, "Failed to parse text component from JSON: '{Json}'.", json);
        }

        return null;
    }

    public static TextComponent FromException(Exception ex)
    {
        var textComponentBuilder = Create();
        FromException(ex, textComponentBuilder, 0);
        return textComponentBuilder.Build();
    }

    private static void FromException(Exception ex, TextComponentBuilder text, int level)
    {
        var text2 = new string(' ', level * 2);
        var value = level == 0 ? "§c" : "§6";
        text.Text($"{text2}{value}{ex.GetType().Name}: §f{ex.Message}\n");
        if (!string.IsNullOrWhiteSpace(ex.StackTrace))
        {
            var array = ex.StackTrace.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
            foreach (var text3 in array) text.Text(text2 + "  §7" + text3.Trim() + "\n");
        }

        if (ex.InnerException != null)
        {
            text.Text(text2 + "§8Caused by:\n");
            FromException(ex.InnerException, text, level + 1);
        }
    }

    public override string ToString()
        => ComponentSerializer.Serialize(this);

    public NbtTag ToNbt()
        => NbtTag.FromObject(this);

    public string ToText()
    {
        if (!(this is TextComponentPlainText { Text: var text }))
            throw new NotSupportedException("Not support text component " + GetType().Name);
        return text + (Extra == null ? string.Empty : string.Join("", Extra.Select(e => e.ToText())));
    }

    public string ToFormatted()
    {
        if (this is not TextComponentPlainText textComponentPlainText)
            throw new NotSupportedException("Not support text component " + GetType().Name);
        return GetStyleFormatted() + textComponentPlainText.Text +
               (Extra == null ? string.Empty : string.Join("", Extra.Select(e => e.ToFormatted())));
    }

    private string GetStyleFormatted() =>
        $"{GetColorFormatted()}{GetBoldFormatted()}{GetItalicFormatted()}{GetUnderlinedFormatted()}{GetStrikethroughFormatted()}{GetObfuscatedFormatted()}";

    private string GetBoldFormatted()
        => GetFormatted(BoolOrEmpty(Bold, "bold"));

    private string GetItalicFormatted()
        => GetFormatted(BoolOrEmpty(Italic, "italic"));

    private string GetUnderlinedFormatted()
        => GetFormatted(BoolOrEmpty(Underlined, "underlined"));

    private string GetStrikethroughFormatted()
        => GetFormatted(BoolOrEmpty(Strikethrough, "strikethrough"));

    private string GetObfuscatedFormatted()
        => GetFormatted(BoolOrEmpty(Obfuscated, "obfuscated"));

    private string GetColorFormatted()
        => GetFormatted(Color);

    private static string GetFormatted(string? format)
    {
        var code = format?.ToLowerInvariant() switch
        {
            "black" => "0",
            "dark_blue" => "1",
            "dark_green" => "2",
            "dark_aqua" => "3",
            "dark_red" => "4",
            "dark_purple" => "5",
            "gold" => "6",
            "gray" => "7",
            "dark_gray" => "8",
            "blue" => "9",
            "green" => "a",
            "aqua" => "b",
            "red" => "c",
            "light_purple" => "d",
            "yellow" => "e",
            "white" => "f",
            "obfuscated" => "k",
            "bold" => "l",
            "strikethrough" => "m",
            "underline" => "n",
            "italic" => "o",
            "reset" => "r",
            _ => string.Empty
        };
        return string.IsNullOrEmpty(code) ? string.Empty : "§" + code;
    }

    private static string BoolOrEmpty(bool? value, string output)
        => value == true ? output : string.Empty;
}
