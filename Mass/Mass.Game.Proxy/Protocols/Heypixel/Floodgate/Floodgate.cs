using System;
using System.Text;
using DotNetty.Buffers;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;

namespace Mass.Game.Proxy.Protocols.Heypixel.Floodgate;

public static class Floodgate
{
    public static void HandleFloodgate(Minecraft.Minecraft minecraft, Action<string, IByteBuffer> sender,
        IByteBuffer data)
    {
        var b = data.ReadByte();
        var windowId = data.ReadShort();
        var json = Encoding.UTF8.GetString(data.ReadAsBytes(data.ReadableBytes));
        switch (b)
        {
            case 0:
                {
                    var form = JsonHelper.Deserialize<Form>(json);
                    if (form == null) break;
                    if (form.Title == "§4§l游戏信息收集与反作弊告知书")
                    {
                        SendFloodgate(sender, (ushort)windowId, "0");
                        break;
                    }

                    var textComponentBuilder2 = TextComponent.Create().Text("§7>§r " + form.Title + "\n").HoverEvent()
                        .Text($"§7容器序号: §b{windowId}")
                        .Build()
                        .Text(form.Content + "\n");
                    for (var num = 0; num < form.Buttons.Count; num++)
                    {
                        var index = num;
                        var button = form.Buttons[num];
                        textComponentBuilder2.Text("§7[" + button.Text.Replace("§l", "").Replace("\n", " ") + "§7]")
                            .HoverEvent().Text($"§7点击执行选项: §b{num}")
                            .Build()
                            .ClickEvent(minecraft, () => { SendFloodgate(sender, (ushort)windowId, index.ToString()); });
                        if (num != form.Buttons.Count - 1) textComponentBuilder2.Text("\n");
                    }

                    minecraft.ShowText(textComponentBuilder2.Build());
                    break;
                }
            case 1:
                {
                    var modal = JsonHelper.Deserialize<Modal>(json);
                    if (modal == null) break;
                    var textComponentBuilder = TextComponent.Create().Text("§7>§r " + modal.Title + "\n").HoverEvent()
                        .Text($"§7容器序号: §b{windowId}")
                        .Build()
                        .Text(modal.Content + "\n")
                        .Text("§7[" + modal.Button1.Replace("§l", "").Replace("\n", " ") + "§7]\n")
                        .HoverEvent()
                        .Text("§7点击执行选项: §a是")
                        .Build()
                        .ClickEvent(minecraft, () => { SendFloodgate(sender, (ushort)windowId, "true"); })
                        .Text("§7[" + modal.Button2.Replace("§l", "").Replace("\n", " ") + "§7]\n")
                        .HoverEvent()
                        .Text("§7点击执行选项: §a否")
                        .Build()
                        .ClickEvent(minecraft, () => { SendFloodgate(sender, (ushort)windowId, "false"); });
                    minecraft.ShowText(textComponentBuilder.Build());
                    break;
                }
        }
    }

    private static void SendFloodgate(Action<string, IByteBuffer> sender, ushort windowId, string buttonId) => sender(
        "floodgate:form", Unpooled.Buffer().WriteShort(windowId).WriteBytes(Encoding.UTF8.GetBytes(buttonId)));
}
