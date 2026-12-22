using System.IO;
using Mass.Domain.Desktop.Entities.Mods;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Game.Launcher.Paths;

namespace Matrix.Core.Java;

public class ShadowServerModPath
{
    public readonly EntitySubItemDownload Item;

    public readonly MinecraftPath Minecraft;
    public readonly string Resource;

    public readonly string ResourceMd5;

    public ShadowServerModPath(EnumGameVersion version, string gameBase, EntityItemDownload download,
        EntitySubItemDownload subItem)
    {
        Resource = Path.Combine(gameBase, download.ItemId);
        ResourceMd5 = Path.Combine(Resource, download.ItemId + ".json");
        Minecraft = new MinecraftPath(Path.Combine(Resource, ".minecraft"), version);
        Item = subItem;
    }
}
