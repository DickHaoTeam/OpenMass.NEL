using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop.Exceptions;
using Mass.Application.Desktop.Security;
using Mass.Application.Extensions;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities.Sy4399;
using RestSharp;
using Serilog;

namespace Mass.Application.Desktop.Pc4399;

public static class Sy4399
{
    public static ILogger Logger { get; } = Log.Logger.Category("4399SY");

    public static async Task RegisterAsync(string username, string password, string email, string realName, string idCard, IWebProxy? proxy = null)
    {
        var cookies = new CookieContainer();
        var options = new RestClientOptions
        {
            CookieContainer = cookies,
            Proxy = proxy
        };
        using var client = new RestClient(options);
        var source = (await client.ExecuteAsync(new RestRequest("https://hm.baidu.com/h.js?0d8e9cf3502496036a00d10b24863c6d").AddHeader("Accept", "*/*").AddHeader("Accept-Language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6").AddHeader("Cache-Control", "no-cache")
            .AddHeader("Connection", "keep-alive")
            .AddHeader("Intervention", "<https://permanently-removed.invalid/feature/5718547946799104>; level=\"warning\"")
            .AddHeader("Pragma", "no-cache")
            .AddHeader("Referer", "https://4399sy.com/")
            .AddHeader("Sec-Fetch-Dest", "script")
            .AddHeader("Sec-Fetch-Mode", "no-cors")
            .AddHeader("Sec-Fetch-Site", "cross-site")
            .AddHeader("Sec-Fetch-Storage-Access", "none")
            .AddHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/151.0.0.0 Safari/537.36 Edg/151.0.0.0")
            .AddHeader("sec-ch-ua", "\"Not=A?Brand\";v=\"99\", \"Microsoft Edge\";v=\"151\", \"Chromium\";v=\"151\"")
            .AddHeader("sec-ch-ua-mobile", "?0")
            .AddHeader("sec-ch-ua-platform", "\"Windows\""), default)).EnsureSuccessStatusCode("未能获取百度统计数据");
        var value = source.Substring("hca:'", "'");
        var text = source.Substring("id:\"", "\"");
        var value2 = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        cookies.Add(new Cookie("session", "6f6b28ab42f77dccf487ccc7ce765aee", "/", "api.4399sy.com"));
        cookies.Add(new Cookie("Hm_lvt_" + text, value2, "/", "api.4399sy.com"));
        cookies.Add(new Cookie("Hm_lpvt_" + text, value2, "/", "api.4399sy.com"));
        cookies.Add(new Cookie("HMACCOUNT", value, "/", "api.4399sy.com"));
        var jsonCallBack = $"jsonp{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        string? captchaId = null;
        for (var i = 0; i < 5; i++)
        {
            RestRequest request = new RestRequest("https://api.4399sy.com/u/").AddParameter("jsoncallback", jsonCallBack).AddParameter("_a", "webReg").AddParameter("user", username)
                .AddParameter("pwd", JsEncrypt.Encrypt(password))
                .AddParameter("encrypted", "1")
                .AddParameter("email", email);
            if (captchaId != null)
            {
                var value3 = await Pc4399Captcha.Solve(captchaId, client);
                request.AddParameter("captchaId", captchaId).AddParameter("captcha", value3);
            }
            request.AddParameter("autoLogin", "1").AddParameter("realName", realName).AddParameter("identityId", idCard)
                .AddHeader("Accept", "*/*")
                .AddHeader("Accept-Language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6")
                .AddHeader("Cache-Control", "no-cache")
                .AddHeader("Connection", "keep-alive")
                .AddHeader("Pragma", "no-cache")
                .AddHeader("Referer", "https://4399sy.com/")
                .AddHeader("Sec-Fetch-Dest", "script")
                .AddHeader("Sec-Fetch-Mode", "no-cors")
                .AddHeader("Sec-Fetch-Site", "same-site")
                .AddHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/151.0.0.0 Safari/537.36 Edg/151.0.0.0")
                .AddHeader("sec-ch-ua", "\"Not=A?Brand\";v=\"99\", \"Microsoft Edge\";v=\"151\", \"Chromium\";v=\"151\"")
                .AddHeader("sec-ch-ua-mobile", "?0")
                .AddHeader("sec-ch-ua-platform", "\"Windows\"");
            var entity4399JsonCallback = JsonHelper.Deserialize<Entity4399JsonCallback>((await client.ExecuteAsync(request, default)).EnsureSuccessStatusCode("未能注册 4399 账号").Replace(jsonCallBack, string.Empty).Trim('(', ')'))
                ?? throw new Pc4399Exception("未能解析 4399 返回数据");
            switch (entity4399JsonCallback.Code)
            {
                default:
                    throw new Pc4399Exception(entity4399JsonCallback.Message);
                case 3000:
                    break;
                case 300:
                    return;
                case 3001:
                    captchaId = entity4399JsonCallback.Result?.CaptchaId ?? ("captchaReqcc" + RandomHelper.GetString(16, "0123456789"));
                    break;
            }
        }
        throw new Pc4399Exception("达到最大次数限制");
    }
}
