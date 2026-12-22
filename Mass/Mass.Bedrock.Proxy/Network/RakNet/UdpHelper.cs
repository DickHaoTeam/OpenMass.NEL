using System;
using System.Net;
using System.Net.Sockets;

namespace Mass.Bedrock.Proxy.Network.RakNet;

public class UdpHelper
{
    public static UdpClient CreateClient(IPEndPoint endpoint)
    {
        UdpClient udpClient = new();
        if (Environment.OSVersion.Platform != PlatformID.MacOSX)
        {
            udpClient.Client.ReceiveBufferSize = int.MaxValue;
            udpClient.Client.SendBufferSize = int.MaxValue;
        }
        udpClient.DontFragment = false;
        udpClient.EnableBroadcast = true;
        if (Environment.OSVersion.Platform != PlatformID.Unix && Environment.OSVersion.Platform != PlatformID.MacOSX)
        {
            var num = 402653184u;
            var ioControlCode = 0x80000000u | num | 0xC;
            udpClient.Client.IOControl((int)ioControlCode, [Convert.ToByte(value: false)], null);
        }
        udpClient.Client.Bind(endpoint);
        return udpClient;
    }
}
