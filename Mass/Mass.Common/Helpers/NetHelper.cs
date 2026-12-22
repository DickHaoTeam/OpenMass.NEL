using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;

namespace Mass.Common.Helpers;

public static class NetHelper
{
    public static int GetAvailablePort()
    {
        var availablePort = GetAvailablePort(Random.Shared.Next(10000, 11000));
        if (availablePort > 0 && availablePort < 12999) return availablePort;
        return 0;
    }

    public static int GetAvailablePort(int startingPort)
    {
        List<int> list = [];
        var iPGlobalProperties = IPGlobalProperties.GetIPGlobalProperties();
        var activeTcpConnections = iPGlobalProperties.GetActiveTcpConnections();
        list.AddRange(from n in activeTcpConnections
                      where n.LocalEndPoint.Port >= startingPort
                      select n.LocalEndPoint.Port);
        var activeTcpListeners = iPGlobalProperties.GetActiveTcpListeners();
        list.AddRange(from n in activeTcpListeners
                      where n.Port >= startingPort
                      select n.Port);
        activeTcpListeners = iPGlobalProperties.GetActiveUdpListeners();
        list.AddRange(from n in activeTcpListeners
                      where n.Port >= startingPort
                      select n.Port);
        for (var num = startingPort; num < 65535; num++)
            if (!list.Contains(num))
                return num;

        return 0;
    }

    public static bool IsPortUsed(uint port)
    {
        if (IsTcpPortUsed(port) == 0) return IsUdpPortUsed(port) != 0;
        return true;
    }

    private static byte IsUdpPortUsed(uint port) =>
        IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners().Any(endPoint => endPoint.Port == port)
            ? (byte)1
            : (byte)0;

    private static byte IsTcpPortUsed(uint port) =>
        IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(endPoint => endPoint.Port == port)
            ? (byte)1
            : (byte)0;
}
