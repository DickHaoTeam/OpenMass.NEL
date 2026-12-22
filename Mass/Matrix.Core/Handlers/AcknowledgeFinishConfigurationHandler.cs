using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Packets.Configuration;
using Mass.Game.Proxy.Packets.Play;

namespace Matrix.Core.Handlers;

public class AcknowledgeFinishConfigurationHandler : IPacketHandler<ServerboundAcknowledgeFinishConfigurationPacket>
{
    public bool Handle(Connection connection, ServerboundAcknowledgeFinishConfigurationPacket packet)
    {
        connection.State = EnumConnectionState.Play;
        var clientboundJoinGamePacket = new ClientboundJoinGamePacket(connection.Version)
        {
            EntityId = 14736,
            Gamemode = 0,
            Dimension = 0,
            Difficulty = 0,
            MaxPlayers = 120,
            LevelType = "",
            ReducedDebugInfo = false,
            IsHardcore = false,
            PreviousGamemode = byte.MaxValue,
            DimensionNames = ["minecraft:overworld"],
            DimensionName = "minecraft:overworld",
            HashedSeed = 2837468111185233165L,
            ViewDistance = 10,
            SimulationDistance = 6,
            EnableRespawnScreen = false,
            IsDebug = false,
            IsFlat = true,
            HasDeathLocation = false,
            DoLimitedCrafting = true,
            EnforcesSecureChat = true,
            SeaLevel = 63
        };
        connection.SendPacket(EnumPacketDirection.Clientbound, clientboundJoinGamePacket);
        connection.SendPacket(EnumPacketDirection.Clientbound, new ClientboundPlayerAbilitiesPacket(connection.Version)
        {
            Flags = EnumPlayerAbilityFlags.Invulnerable | EnumPlayerAbilityFlags.Flying |
                    EnumPlayerAbilityFlags.AllowFlying,
            FlyingSpeed = 0f,
            WalkingSpeed = 0f
        });
        connection.SendPacket(EnumPacketDirection.Clientbound,
            new ClientboundSynchronizePlayerPositionPacket(connection.Version)
            {
                X = 0.0,
                Y = 100.0,
                Z = 0.0,
                Yaw = 0f,
                Pitch = 0f,
                Flags = 0,
                TeleportId = 1
            });
        connection.SendPacket(EnumPacketDirection.Clientbound, new ClientboundGameEventPacket(connection.Version)
        {
            Event = 13,
            Value = 0f
        });
        var data = BuildEmptyChunkData(24u, connection.Version);
        for (var i = -5; i <= 5; i++)
            for (var j = -5; j <= 5; j++)
            {
                var clientboundChunkDataPacket = new ClientboundChunkDataPacket(connection.Version)
                {
                    ChunkX = i,
                    ChunkZ = j,
                    Heightmaps = connection.Version == EnumProtocolVersion.V12111 ? null : new NbtTagCompound(),
                    Data = data,
                    BlockEntities = [],
                    SkyLightMask = [],
                    BlockLightMask = [],
                    EmptySkyLightMask = [67108863L],
                    EmptyBlockLightMask = [67108863L],
                    SkyLights = [],
                    BlockLights = []
                };
                connection.SendPacket(EnumPacketDirection.Clientbound, clientboundChunkDataPacket);
            }

        _ = connection.StartHeartbeatAsync();
        return false;
    }

    private static byte[] BuildEmptyChunkData(uint sectionCount, EnumProtocolVersion version)
    {
        var num = version == EnumProtocolVersion.V12111 ? 6 : 8;
        checked
        {
            return new byte[unchecked((int)sectionCount) * num];
        }
    }
}
