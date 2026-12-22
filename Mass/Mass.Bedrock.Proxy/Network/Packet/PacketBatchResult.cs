using System;
using System.Collections.Generic;

namespace Mass.Bedrock.Proxy.Network.Packet;

public sealed class PacketBatchResult
{
    public byte[] Data { get; init; } = [];

    public bool HasPackets { get; init; }

    public List<PacketBase> AfterPackets { get; } = [];
}
