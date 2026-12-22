using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Metadata.Values;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 26)]
public class MetadataPaintingVariant(EnumProtocolVersion version) : MetadataVarIntValue(version)
{
}
