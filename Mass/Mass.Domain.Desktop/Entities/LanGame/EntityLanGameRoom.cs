using System;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.LanGame;

public class EntityLanGameRoom : IDesktopGame
{
    public string EntityId { get; set; }

    public string Name { get; set; }

    public string Author { get; set; }

    public string Description { get; set; }

    public int PlayerCount { get; set; }

    public int MaxCount { get; set; }

    public int LikeCount { get; set; }

    public string ImageUrl { get; set; } = string.Empty;

    public EnumGameType GameType { get; set; }

    public uint RoomId { get; set; }

    public string RoomName { get; set; }

    public uint HostId { get; set; }

    public EnumGameVersion GameVersion { get; set; }

    public string Guid { get; set; }

    public string Ip { get; set; }

    public int Port { get; set; }

    public EntityLanGameTips Tips { get; set; }

    public EntityLanGameRoom(EntityLanGameRoomInfo room)
    {
        Tips = JsonHelper.Deserialize<EntityLanGameTips>(room.Tips) ?? throw new InvalidOperationException("Invalid LAN game room tips.");
        Guid = Tips.Guid.Replace("MCGame", "LanGame");
        GameVersion = (EnumGameVersion)Tips.Version;
        HostId = room.HostId;
        RoomName = room.Name;
        RoomId = room.RoomId;
        var array = room.ServerAddress.Split(':');
        Ip = array[0];
        Port = Convert.ToInt32(array[1]);
        EntityId = "0";
        Name = room.Name;
        Author = Tips.NickName;
        Description = Tips.NickName + "的世界";
        PlayerCount = (int)(room.Cap - room.Free);
        MaxCount = (int)room.Cap;
        LikeCount = 0;
        GameType = EnumGameType.LanGame;
    }
}
