namespace Mass.Game.Proxy.Network.Metadata.Values;

public class MetadataEntry(int index, IMetadata value)
{
    public int Index { get; set; } = index;

    public IMetadata Value { get; set; } = value;
}
