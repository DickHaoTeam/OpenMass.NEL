using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Metadata.Values;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 28)]
public class MetadataArmadilloState(EnumProtocolVersion version) : MetadataVarIntValue(version)
{
}
