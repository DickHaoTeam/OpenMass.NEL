using System;
using System.IO;
using Mass.Domain.Desktop.Entities.Mods;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Game.Launcher.Paths;

public class ComponentPath : GamePath
{
    public readonly bool IsDirectory;

    public readonly string Target;

    public readonly string Source;

    public readonly string ComponentName;

    public readonly string ComponentZip;

    public readonly string ComponentMd5;

    public readonly string ComponentCache;

    public readonly string ComponentExtension;

    public readonly EntitySubItemDownload Item;

    public readonly bool IsShaderPack;

    public readonly bool IsResourcePack;

    public ComponentPath(string @base, EntityItemDownload download, EntitySubItemDownload subItem)
    {
        ComponentExtension = download.MasterType switch
        {
            EnumItemMasterType.Functional => ".jar",
            EnumItemMasterType.GamePlay => "",
            EnumItemMasterType.Visual => ".zip",
            _ => throw new NotSupportedException($"不支持的组件类型 {download.MasterType}"),
        };
        var path = download.MasterType switch
        {
            EnumItemMasterType.GamePlay => "",
            EnumItemMasterType.Visual => download.SubType switch
            {
                EnumItemSubType.Shadow => "shaderpacks",
                EnumItemSubType.Material => "resourcepacks",
                _ => throw new NotSupportedException($"不支持的视觉组件类型 {download.SubType}")
            },
            EnumItemMasterType.Functional => "mods",
            _ => throw new NotSupportedException($"不支持的组件类型 {download.MasterType}")
        };
        ComponentName = download.ResourceName + ComponentExtension;
        var path2 = download.ItemId + ".md5";
        IsShaderPack = download.MasterType == EnumItemMasterType.Visual && download.SubType == EnumItemSubType.Shadow;
        IsResourcePack = download.MasterType == EnumItemMasterType.Visual && download.SubType == EnumItemSubType.Material;
        IsDirectory = download.MasterType == EnumItemMasterType.GamePlay;
        Target = Path.Combine(path, ComponentName);
        Item = subItem;
        Source = Path.Combine(@base, ComponentName);
        ComponentMd5 = Path.Combine(@base, path2);
        ComponentZip = Path.Combine(Files, subItem.ResourceName);
        ComponentCache = Path.Combine(Cache, subItem.ResourceMd5);
    }
}
