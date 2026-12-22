using System.Collections.Generic;

namespace Mass.Game.Launcher.Entities.Rpc;

public class EntityGameDescription
{
    public string NickName { get; set; } = string.Empty;

    public uint Version { get; set; }

    public string Guid { get; set; } = string.Empty;

    public List<ulong> ComponentList { get; set; } = [];
}
