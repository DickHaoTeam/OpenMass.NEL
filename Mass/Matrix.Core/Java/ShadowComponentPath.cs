using System.IO;
using Mass.Domain.Desktop.Entities.Mods;

namespace Matrix.Core.Java;

public class ShadowComponentPath
{
    public readonly string ComponentCache;

    public readonly string ComponentDic;

    public readonly string ComponentFlag;

    public readonly string ComponentMd5;

    public readonly string ComponentName;

    public readonly string ComponentSource;

    public readonly string ComponentZip;

    public readonly EntitySubItemDownload Item;
    public readonly string Target;

    public ShadowComponentPath(ShadowJavaGamePath path, EntityItemDownload download, EntitySubItemDownload subItem)
    {
        ComponentName = download.ResourceName + ".jar";
        Target = Path.Combine("mods", ComponentName);
        Item = subItem;
        ComponentDic = Path.Combine(path.ComponentCache, download.ResourceName);
        ComponentSource = Path.Combine(ComponentDic, subItem.ResourceMd5, ComponentName);
        ComponentMd5 = Path.Combine(ComponentDic, download.ItemId + "_versiontomd5.json");
        ComponentFlag = Path.Combine(ComponentDic, download.ItemId + "_downloadFlag.json");
        ComponentZip = Path.Combine(path.Temp, subItem.ResourceName);
        ComponentCache = Path.Combine(path.Cache, subItem.ResourceMd5);
    }
}
