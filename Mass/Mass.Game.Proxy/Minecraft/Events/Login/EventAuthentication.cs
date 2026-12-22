using System;
using Mass.Application.Event;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Game.Proxy.Minecraft.Events.Login;

public class EventAuthentication(
    Minecraft minecraft,
    string userId,
    string userToken,
    string gameId,
    EnumGameType gameType,
    EnumGameVersion gameVersion,
    string modHashList,
    string serverIdHash) : EventMinecraft(minecraft), IEventCancellable
{
    public readonly string GameId = gameId;

    public readonly EnumGameType GameType = gameType;

    public readonly EnumGameVersion GameVersion = gameVersion;

    public readonly string ModHashList = modHashList;

    public readonly string ServerIdHash = serverIdHash;
    public readonly string UserId = userId;

    public readonly string UserToken = userToken;

    public bool NeedEncryption { get; set; } = true;

    public Exception? FailedReason { get; set; }
}
