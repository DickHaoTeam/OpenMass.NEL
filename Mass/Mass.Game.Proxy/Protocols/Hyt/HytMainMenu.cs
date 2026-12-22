using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Protocols.Germ;
using Mass.Game.Proxy.Protocols.Germ.Serverbound;

namespace Mass.Game.Proxy.Protocols.Hyt;

public static class HytMainMenu
{
    private static readonly List<Menu> MainMenu =
    [
        new("起床战争", "保护可以使你重生的床，\n收集资源，\n依靠策略与智慧打败对手")
        {
            { "练习场", "BEDWAR/bw-dalu" },
            { "8队单人 绝杀模式", "BEDWAR/bw-solo" },
            { "8队双人 绝杀模式", "BEDWAR/bw-double" },
            { "4队4人 绝杀模式", "BEDWAR/bw-team" },
            { "无限火力16", "BEDWAR/bwxp16new" },
            { "无限火力32", "BEDWAR/bwxp-32" }
        },
        new("空岛战争", "运气与实力的对决!\n收集装备与资源,\n将其他玩家全部打败!")
        {
            { "空岛战争 单人", "SKYWAR/nskywar" },
            { "空岛战争 双人", "SKYWAR/nskywar-double" }
        },
        new("个人竞技", "展现你真正的实力的时候到了\n击败所有的玩家获得胜利吧")
        {
            { "废土", "FIGHT/bihusuo" },
            { "吃鸡荒野", "FIGHT/pubg-kit" },
            { "职业战争", "FIGHT/kb-game" },
            { "竞技场（等级限制）", "FIGHT/arenaPVP" },
            { "天坑之战", "FIGHT/the-pit" }
        },
        new("团队竞技", "与你的队友一起合作\n战胜各种挑战来获得胜利吧")
        {
            { "枪械起床", "TEAM_FIGHT/csbwxp-32" },
            { "职业无限火力起床", "TEAM_FIGHT/bwkitxp-32" },
            { "核心战争", "TEAM_FIGHT/anni" },
            { "战墙", "TEAM_FIGHT/battlewalls" },
            { "巨人战争", "TEAM_FIGHT/skygiants" },
            { "吃鸡单人", "TEAM_FIGHT/pubg-solo" }
        },
        new("生存游戏", "区别于原版的生存\n让你体验全新的生存玩法")
        {
            { "单方块", "SURVIVE/oneblock" },
            { "空岛", "SURVIVE/zskyblock" },
            { "监狱风云", "SURVIVE/zjyfy" },
            { "仙境", "SURVIVE/xianjing" },
            { "钻石大陆", "SURVIVE/zuanshi" },
            { "龙域生存", "SURVIVE/zlysc" }
        },
        new("休闲游戏", "进行一场轻松愉快的游戏\n来休息一下吧")
        {
            { "守卫水晶", "LEISURE/tower" },
            { "小游戏派对", "LEISURE/mg-game" },
            { "抢羊大作战", "LEISURE/sq-team" },
            { "叠叠乐", "LEISURE/stackgame" },
            { "烫手山芋", "LEISURE/hp-game" },
            { "狼人杀", "LEISURE/ww-game" }
        }
    ];

    public static TextComponent GetMainMenu(Minecraft.Minecraft minecraft, Action<GermPacket> sendGermPacket)
    {
        var textComponentBuilder = TextComponent.Create();
        for (var i = 0; i < MainMenu.Count; i++)
        {
            var index = i;
            var menu = MainMenu[index];
            textComponentBuilder.Text("§e§l✧§6§l" + (string?)menu.Name).HoverEvent().Text((string)menu.Description)
                .Build()
                .ClickEvent(minecraft, () =>
                {
                    var textComponentBuilder2 = TextComponent.Create();
                    for (var j = 0; j < menu.Count; j++)
                    {
                        var kvp = menu.ElementAt(j);
                        textComponentBuilder2.Text("§e§l✧§6§l" + kvp.Key).HoverEvent().Text("§e点击执行=> §6§l" + kvp.Value)
                            .Build()
                            .ClickEvent(minecraft, () =>
                            {
                                sendGermPacket(new HytGermGuiScript("GUI$mainmenu@entry/", JsonSerializer.Serialize(new
                                {
                                    entry = index,
                                    sid = kvp.Value
                                })));
                            });
                        if (j != menu.Count - 1) textComponentBuilder2.Text(" ");
                    }

                    minecraft.ShowText(textComponentBuilder2.Build());
                });
            if (i != MainMenu.Count - 1) textComponentBuilder.Text(" ");
        }

        return textComponentBuilder.Build();
    }

    private class Menu(string name, string description) : Dictionary<string, string>
    {
        public readonly object Description = description;
        public readonly object Name = name;
    }
}
