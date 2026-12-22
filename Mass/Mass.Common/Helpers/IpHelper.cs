using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using Mass.Common.Extensions;
using Mass.Domain.Entities.IP;

namespace Mass.Common.Helpers;

public static class IpHelper
{
    public static EntityIpInfo? Cache;

    public static async Task InitAsync()
    {
        using var handler = new HttpClientHandler
        {
            UseProxy = false,
            Proxy = null
        };
        using var client = new HttpClient(handler);
        var text = (await client.GetStringAsync("https://ip.cn/")).Substring("var _ticket = \"", "\"");
        var entityIp = await client.GetFromJsonAsync<EntityIp>("https://my.ip.cn/json/?ticket=" + text,
            JsonHelper.CamelCaseOptions);
        if (entityIp == null) throw new NullReferenceException("ip.cn 返回数据为空");
        if (!entityIp.Status || entityIp.Code != 0) throw new InvalidOperationException(entityIp.Msg);
        Cache = entityIp.Data;
    }

    public static string[] GetLocalIpAddresses()
    {
        string[] virtualKeywords = ["Virtual", "VMware", "VirtualBox", "Hyper-V"];
        return
        [
            .. from ip in (from ni in NetworkInterface.GetAllNetworkInterfaces()
                where ni.OperationalStatus == OperationalStatus.Up && ni.Supports(NetworkInterfaceComponent.IPv4) &&
                      (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                       ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) &&
                      !virtualKeywords.Any(keyword => ni.Description.Contains(keyword))
                select ni).SelectMany(ni => ni.GetIPProperties().UnicastAddresses)
            where ip.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip.Address)
            select ip.Address.ToString()
        ];
    }
}
