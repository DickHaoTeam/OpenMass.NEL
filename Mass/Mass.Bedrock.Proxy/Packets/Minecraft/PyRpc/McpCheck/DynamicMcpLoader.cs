using System;
using System.Linq;
using System.Text;
using Mass.Common.Extensions;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc.McpCheck;

public class DynamicMcpLoader
{
    private readonly string _salt1;

    private readonly string _salt2;

    public DynamicMcpLoader(byte[] mcp)
    {
        (_salt1, _salt2) = Redirect.FindSalt(Redirect.ReadModule(mcp));
    }

    private string CalcCheckNum(string data)
 => Encoding.ASCII.GetBytes(_salt1 + data + _salt2).Md5Hex(upperCase: false);

    public object[] GetCheckNum(string salt, string engineVersion, string osName, string patchVersion, string systemPlatform, int runtimePlatform, long playerId)
    {
        var staticCheckNumClient = GetStaticCheckNumClient(salt);
        var text = string.Join("", staticCheckNumClient.Select((char c) => (c * 2 + 5) ^ 0xFF));
        var data = text + engineVersion + osName + patchVersion + systemPlatform + runtimePlatform + "12" + playerId;
        var text2 = CalcCheckNum(data);
        var array = new string[5];
        var text3 = staticCheckNumClient;
        array[0] = text3.Substring(16, text3.Length - 16);
        array[1] = "False[]";
        array[2] = GetCheckVersion().ToString();
        array[3] = text2;
        array[4] = staticCheckNumClient.Substring(0, 16);
        var text4 = CalcCheckNum(string.Concat(array));
        return
        [
            staticCheckNumClient,
            text4,
            false,
            Array.Empty<object>(),
            "",
            "",
            GetCheckVersion(),
            text2
        ];
    }

    private string GetStaticCheckNumClient(string salt)
 => CalcCheckNum(salt + "0");

    private byte GetCheckVersion()
 => 3;
}
