using System;
using System.Linq;
using Mass.Game.Proxy.Network.Component.Chat.Events.ClickEvents;
using Mass.Game.Proxy.Network.Component.Chat.Values;

namespace Mass.Game.Proxy.Network.Component.Chat.Builders;

public class TextComponentBuilder
{
    public TextComponent? Component { get; set; }

    public TextComponentBuilder Text(string text)
    {
        return Append(new TextComponentPlainText
        {
            Text = text
        });
    }

    public TextComponentBuilder ClickEvent(Minecraft.Minecraft minecraft, Action action)
    {
        Guid value;
        do
        {
            value = Guid.NewGuid();
        } while (!minecraft.RegisterTrigger(value.ToString("D"), action));

        ClickEvent(EnumClickEvent.RunCommand, $"/trigger {value:D}");
        return this;
    }

    public TextComponentBuilder ClickEvent(EnumClickEvent action, string value)
    {
        var last = GetLast();
        last.ClickEvent = action switch
        {
            EnumClickEvent.RunCommand => new ClickEventRunCommand(value),
            EnumClickEvent.ChangePage => new ClickEventChangePage(value),
            EnumClickEvent.SuggestCommand => new ClickEventSuggestCommand(value),
            EnumClickEvent.OpenFile => new ClickEventOpenFile(value),
            EnumClickEvent.OpenUrl => new ClickEventOpenUrl(value),
            EnumClickEvent.CopyClipboard => new ClickEventCopyClipboard(value),
            _ => throw new InvalidOperationException()
        };
        return this;
    }

    public HoverEventBuilder HoverEvent()
        => new(this, GetLast());

    private TextComponent GetLast()
    {
        if (Component != null)
        {
            if (Component.Extra != null && Component.Extra.Count != 0) return Component.Extra.Last();
            return Component;
        }

        throw new InvalidOperationException();
    }

    public TextComponent Build()
        => Component ?? throw new InvalidOperationException();

    public TextComponentBuilder Append(TextComponent textComponent)
    {
        if (Component != null)
        {
            Component.Extra ??= [];
            Component.Extra.Add(textComponent);
        }
        else
        {
            Component = textComponent;
        }

        return this;
    }
}
