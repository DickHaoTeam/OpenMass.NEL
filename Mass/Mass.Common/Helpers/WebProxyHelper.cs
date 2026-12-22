using System.Net;

namespace Mass.Common.Helpers;

public static class WebProxyHelper
{
    public static WebProxy? CreateProxied(string address)
    {
        if (!string.IsNullOrWhiteSpace(address))
            return new WebProxy(address)
            {
                BypassProxyOnLocal = false,
                UseDefaultCredentials = false
            };
        return null;
    }
}
