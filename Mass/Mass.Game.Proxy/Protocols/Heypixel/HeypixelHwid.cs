using System;
using System.Collections.Generic;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public class HeypixelHwid
{
    public Guid ClientGuid { get; set; }

    public int ClassesCount { get; set; }

    public int DllCount { get; set; }

    public string McDownloadPath { get; set; } = string.Empty;

    public string JavaPath { get; set; } = string.Empty;

    public string[] CpuInfo { get; set; } = [];

    public string[] MotherboardInfo { get; set; } = [];

    public string[][] NetworkCardInfo { get; set; } = [];

    public string[][] DiskInfo { get; set; } = [];

    public string[] UserListInfo { get; set; } = [];

    public HeypixelMod[] Mods { get; set; } = [];

    public Dictionary<string, long> UserInfo { get; set; } = [];

    public HeypixelMod[] EncryptMods { get; set; } = [];

    public string? Notice { get; set; }

    public int Version { get; set; }
}
