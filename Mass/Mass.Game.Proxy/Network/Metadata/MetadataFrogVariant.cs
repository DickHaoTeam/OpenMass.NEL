using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Metadata.Values;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 24)]
public class MetadataFrogVariant(EnumProtocolVersion version) : MetadataVarIntValue(version)
{
}
