using System.IO;
using Mass.Domain.Desktop.Entities.Mods;
using Mass.Game.Launcher.Java;

namespace Mass.Game.Launcher.Paths;

public class ServerModPath : GamePath
{
    public readonly string Resource;

    public readonly string ResourceMd5;

    public readonly string Mods;

    public readonly MinecraftPath Minecraft;

    public readonly EntitySubItemDownload Item;

    public ServerModPath(EntityLaunchJavaGame args, string gameBase, EntityItemDownload download, EntitySubItemDownload subItem)
    {
        Resource = Path.Combine(gameBase, download.ItemId);
        ResourceMd5 = Path.Combine(Resource, download.ItemId + ".md5");
        Mods = Path.Combine(gameBase, "mods", download.ItemId);
        Minecraft = new MinecraftPath(Path.Combine(Resource, ".minecraft"), args.GameVersion);
        Item = subItem;
    }
}
