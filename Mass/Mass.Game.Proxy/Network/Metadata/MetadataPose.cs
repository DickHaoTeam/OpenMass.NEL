using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Metadata.Values;

namespace Mass.Game.Proxy.Network.Metadata;

[Metadata(EnumProtocolVersion.V1206, 21)]
public class MetadataPose(EnumProtocolVersion version) : MetadataVarIntValue(version)
{
}
