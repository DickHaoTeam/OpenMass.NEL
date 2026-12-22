using System;

namespace Mass.Game.Proxy.Minecraft.Protocol;

[AttributeUsage(AttributeTargets.Class)]
public class ProtocolAttribute(string gameId, bool hasGame) : Attribute
{
    public readonly string GameId = gameId;

    public readonly bool HasGame = hasGame;
}
