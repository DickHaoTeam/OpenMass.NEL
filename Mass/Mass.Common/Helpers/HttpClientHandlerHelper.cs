using System.Net.Http;

namespace Mass.Common.Helpers;

public static class HttpClientHandlerHelper
{
    public static HttpClientHandler CreateProxied(string address)
    {
        var webProxy = WebProxyHelper.CreateProxied(address);
        return new HttpClientHandler
        {
            Proxy = webProxy,
            UseProxy = webProxy != null
        };
    }
}
