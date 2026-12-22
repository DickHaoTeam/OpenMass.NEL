using Mass.Game.Proxy.Protocols.FakeForge;
using Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

namespace Mass.Game.Proxy.Protocols.Orange;

public class OrangeProtocol : FakeForgeProtocol
{
    public OrangeProtocol()
        : base(
            [
                "FML|HS", "FML", "FML|MP", "FML", "FORGE", "antimod", "dragoncore:main", "netoptimize",
                "xaerominimap:main", "mobends",
                "armourers"
            ],
            [
                new FmlMod("minecraft", "1.12.2"),
                new FmlMod("departmod", "1.0"),
                new FmlMod("armourers_workshops", "1.12.2-0.49.1"),
                new FmlMod("screenshotmod", "1.0"),
                new FmlMod("vexview", "2.6.10"),
                new FmlMod("basemodneteasecore", "1.9.4"),
                new FmlMod("skincoremod", "1.12.2"),
                new FmlMod("nshowmod", "1.0"),
                new FmlMod("smoothfont", "mc1.12.2-2.0"),
                new FmlMod("fullscreenpopup", "1.12.2.38000"),
                new FmlMod("xaerominimap", "21.4.1"),
                new FmlMod("mcp", "9.42"),
                new FmlMod("skinmod", "1.0"),
                new FmlMod("smoothfontcore", "mc1.12.2-2.0"),
                new FmlMod("playermanager", "1.0"),
                new FmlMod("departcoremod", "1.12.2"),
                new FmlMod("mcbasemod", "1.0"),
                new FmlMod("mercurius_updater", "1.0"),
                new FmlMod("shulkerboxviewer", "1.5"),
                new FmlMod("FML", "8.0.99.99"),
                new FmlMod("neteasecore", "1.12.2"),
                new FmlMod("antimod", "2.0"),
                new FmlMod("foamfixcore", "7.7.4"),
                new FmlMod("networkmod", "1.11.2"),
                new FmlMod("xaerominimap_core", "1.12.2-1.0"),
                new FmlMod("foamfix", "0.10.10-1.12.2"),
                new FmlMod("netoptimize", "1.0"),
                new FmlMod("forge", "14.23.5.2768"),
                new FmlMod("dragoncore", "2.0.0"),
                new FmlMod("friendplaymod", "1.0"),
                new FmlMod("resourcepackorganizer", "1.0.4"),
                new FmlMod("filtermod", "1.0"),
                new FmlMod("mobends", "0.24")
            ])
    {
    }
}
