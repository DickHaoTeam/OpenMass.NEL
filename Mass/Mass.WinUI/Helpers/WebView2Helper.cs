using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace Mass.WinUI.Helpers;

public static class WebView2Helper
{
    private static CoreWebView2Environment? Environment { get; set; }

    public static async Task<CoreWebView2Environment> GetEnvironment()
    {
        if (Environment is null)
            Environment = await CoreWebView2Environment.CreateWithOptionsAsync(null,
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WebView2"), new CoreWebView2EnvironmentOptions());
        return Environment;
    }
}
