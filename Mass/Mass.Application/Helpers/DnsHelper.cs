using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Mass.Domain.Entities.Dns;

namespace Mass.Application.Helpers;

public static class DnsHelper
{
    private static readonly string[] DnsServers = ["https://dns.alidns.com/resolve?name=", "https://doh.pub/dns-query?name="];

    public static async Task<HashSet<string>> QueryDnsAsync(string address)
    {
        using var client = new HttpClient();
        List<string> dnsList = [];
        foreach (var server in DnsServers)
        {
            try
            {
                var result = await client.GetFromJsonAsync<EntityDns>(server + address);
                if (result?.Answer != null) dnsList.AddRange(result.Answer.Select(d => d.Ip));
            }
            catch
            {
            }
        }
        var hashSet = new HashSet<string>(dnsList);
        hashSet.Remove(string.Empty);
        return hashSet;
    }
}
