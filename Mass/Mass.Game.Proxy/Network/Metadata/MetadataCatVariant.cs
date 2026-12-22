using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Metadata.Values;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 22)]
public class MetadataCatVariant(EnumProtocolVersion version) : MetadataVarIntValue(version)
{
}
