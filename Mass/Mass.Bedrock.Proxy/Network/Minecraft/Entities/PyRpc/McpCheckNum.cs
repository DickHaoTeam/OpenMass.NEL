using System;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities.PyRpc;

public class McpCheckNum
{
    public string Salt { get; set; } = string.Empty;

    public object[] MemCheckList { get; set; } = [];

    public object[] SecondExtraData { get; set; } = [];
}
