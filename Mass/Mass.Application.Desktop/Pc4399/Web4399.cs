using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop.Exceptions;
using Mass.Application.Exceptions;
using Mass.Application.Extensions;
using Mass.Application.Services;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities.Web4399;
using Mass.Domain.ValueObjects;
using RestSharp;
using Serilog;

namespace Mass.Application.Desktop.Pc4399;

public static class Web4399
{
    public static ILogger Logger { get; } = Log.Logger.Category("4399Web");

    public static async Task RegisterAsync(string username, string password, string qq, string name, string idCard, IWebProxy? proxy = null)
    {
        var jsonCallBack = $"jQuery17205039414424917374_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        CookieContainer cookieContainer = new();
        var options = new RestClientOptions
        {
            CookieContainer = cookieContainer,
            Proxy = proxy
        };
        using var client = new RestClient(options);
        cookieContainer.Add(new Cookie("WEB_REFERER", "https://web.4399.com/user/reg.php?__p__=https%253A%252F%252Fweb.4399.com%252Fuser%252Freg.php%253Fbaseoid%253D%2526oid%253D&", "/", "4399.com"));
        EntityWeb4399Check entityWeb4399Check = Deserialize<EntityWeb4399Check>((await client.ExecuteAsync(new RestRequest("https://web.4399.com/user/").AddParameter("_c", "login").AddParameter("_a", "checkUser").AddParameter("user", username)
            .AddParameter("jsoncallback", jsonCallBack)
            .AddParameter("_", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()), default)).EnsureSuccessStatusCode("未能获取加密密钥"));
        var encryptPassword = Web4399Action.Encode4399(password, entityWeb4399Check.Data);
        var captcha = "";
        EntityWeb4399Register entityWeb4399Register;
        for (var i = 0; ; i++)
        {
            if (i >= 5)
            {
                return;
            }
            RestRequest request = new RestRequest("https://web.4399.com/user/").AddParameter("_c", "reg").AddParameter("jsoncallback", jsonCallBack).AddParameter("cid", "3000")
                .AddParameter("login_name", username)
                .AddParameter("login_password", encryptPassword)
                .AddParameter("relogin_pwd", encryptPassword)
                .AddParameter("qq", qq)
                .AddParameter("true_name", name)
                .AddParameter("sfz", idCard)
                .AddParameter("encrypt", "1")
                .AddParameter("_", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            if (!string.IsNullOrWhiteSpace(captcha))
            {
                request.AddParameter("chk_code", captcha);
            }
            entityWeb4399Register = Deserialize<EntityWeb4399Register>((await client.ExecuteAsync(request, default)).EnsureSuccessStatusCode("未能注册 4399 账号"));
            if (!entityWeb4399Register.Msg.Contains("需校验验证码") && !entityWeb4399Register.Msg.Contains("验证码错误"))
            {
                break;
            }
            var captcha2 = await client.DownloadDataAsync(new RestRequest("https://web.4399.com/util/").AddParameter("_c", "code").AddParameter("t", "reg").AddParameter("_", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
            try
            {
                Logger.Information("Solving captcha.");
                if (captcha2 == null) throw new Pc4399Exception("未能获取验证码");
                captcha = await MassService.Instance.SolveCaptchaAsync(1, captcha2);
                Logger.Information("Solved captcha result {CaptchaResult}.", captcha);
            }
            catch (MassException ex)
            {
                if (ex.Response.ResultCode != EnumMassStatus.Failed)
                {
                    throw;
                }
            }
        }
        if (entityWeb4399Register == null || entityWeb4399Register.Code != 300 || !entityWeb4399Register.State)
        {
            throw new Pc4399Exception(entityWeb4399Register?.Msg ?? "未能注册 4399 账号");
        }
        T Deserialize<T>(string s) => JsonHelper.Deserialize<T>(Trim(s))!;
        string Trim(string s) => s.Replace(jsonCallBack, string.Empty).Trim('(', ')');
    }
}
