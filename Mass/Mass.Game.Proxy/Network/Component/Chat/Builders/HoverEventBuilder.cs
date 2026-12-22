using Mass.Game.Proxy.Network.Component.Chat.Events.HoverEvents;

namespace Mass.Game.Proxy.Network.Component.Chat.Builders;

public class HoverEventBuilder(TextComponentBuilder builder, TextComponent parent)
{
    public TextComponent? Component { get; set; }

    public HoverEventBuilder Text(string text)
    {
        var textComponentPlainText = new TextComponentPlainText
        {
            Text = text
        };
        if (Component != null)
        {
            Component.Extra ??= [];
            Component.Extra.Add(textComponentPlainText);
        }
        else
        {
            Component = textComponentPlainText;
        }

        return this;
    }

    public TextComponentBuilder Build()
    {
        parent.HoverEvent = new HoverEventShowText
        {
            Value = Component
        };
        return builder;
    }
}
