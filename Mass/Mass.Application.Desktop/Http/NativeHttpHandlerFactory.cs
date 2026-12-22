using System;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using RestSharp;

namespace Mass.Application.Desktop.Http;

public static class NativeHttpHandlerFactory
{
    public static RestClientOptions CreateOptions(CookieContainer cookies, IWebProxy? proxy = null)
    {
        return new RestClientOptions
        {
            CookieContainer = cookies,
            Proxy = proxy,
            ConfigureMessageHandler = (HttpMessageHandler _) => Create(cookies, proxy)
        };
    }

    public static HttpMessageHandler Create(CookieContainer cookies, IWebProxy? proxy = null)
    {
        if (!OperatingSystem.IsWindows() || !string.Equals(Environment.GetEnvironmentVariable("MASS_TLS_TRANSPORT"), "winhttp", StringComparison.OrdinalIgnoreCase))
        {
            return new BouncyCastleHttpHandler(cookies, proxy);
        }
        return new WinHttpHandler
        {
            CookieUsePolicy = CookieUsePolicy.UseSpecifiedCookieContainer,
            CookieContainer = cookies,
            AutomaticDecompression = DecompressionMethods.All,
            SslProtocols = (SslProtocols.Tls12 | SslProtocols.Tls13),
            WindowsProxyUsePolicy = ((proxy == null) ? WindowsProxyUsePolicy.UseWinInetProxy : WindowsProxyUsePolicy.UseCustomProxy),
            Proxy = proxy
        };
    }
}
