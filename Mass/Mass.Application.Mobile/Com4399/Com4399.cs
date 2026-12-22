using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop.Exceptions;
using Mass.Application.Desktop.Http;
using Mass.Application.Desktop.Pc4399;
using Mass.Application.Extensions;
using Mass.Application.Mobile.Exceptions;
using Mass.Application.Mobile.Extensions;
using Mass.Application.Services;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Entities.Mass;
using Mass.Domain.Mobile.Entities;
using Mass.Domain.Mobile.Entities.Com4399;
using Mass.Domain.Mobile.Entities.Game;
using Mass.Domain.Mobile.Entities.SAuth;
using RestSharp;
using Serilog;

namespace Mass.Application.Mobile.Com4399;

public class Com4399(EntityCom4399Device device, string sdkVersion)
{
    private static ILogger Logger { get; } = Log.Logger.Category("4399COM");

    public static Com4399 Instance { get; } = new Com4399(new EntityCom4399Device("115716", EntityPatchInfo.Com4399.PatchVersion, "com.netease.mc.m4399"), "3.12.2.503");

    public async Task<string> RandomAsync(Func<(string, string)>? randomCallback = null, Action<string, string>? accountCallback = null, IWebProxy? proxy = null)
    {
        if (randomCallback == null)
        {
            randomCallback = Random;
        }
        string username = default!;
        string password = default!;
        RandomAccount();
        for (var i = 0; i < 5; i++)
        {
            try
            {
                EntityMassIdentity entityMassIdentity = await MassService.Instance.ConsumeIdentityAsync();
                var qq = RandomHelper.GetString(System.Random.Shared.Next(8, 10), "0123456789").TrimStart('0');
                Logger.Information("Attempting to register {Username} {Password}.", username, password);
                await Web4399.RegisterAsync(username, password, qq, entityMassIdentity.RealName, entityMassIdentity.IdCardNumber, proxy);
                break;
            }
            catch (Exception ex) when (ex is Pc4399Exception || ex is HttpRequestException)
            {
                Logger.Error(ex, "Failed to register mobile 4399 account.");
                RandomAccount();
                if (i == 4)
                {
                    throw new HttpRequestException("未能注册移动端 4399 账号，达到最大次数限制");
                }
                if (i > 0)
                {
                    Logger.Information("Attempting registration attempt #{AttemptNumber}.", i + 1);
                }
            }
        }
        Logger.Information("Attempting to Login {Username} {Password}.", username, password);
        return await LoginAsync(username, password);
        static (string, string) Random()
        {
            return (RandomHelper.GetString(10), RandomHelper.GetString(10));
        }
        void RandomAccount()
        {
            (username, password) = randomCallback();
            accountCallback?.Invoke(username, password);
        }
    }

    public async Task<string> LoginAsync(string username, string password)
 => await LoginAsync(username, password, 0);

    private async Task<string> LoginAsync(string username, string password, int retry, string? captchaCode = null, string? captchaId = null)
    {
        if (retry > 5)
        {
            throw new Com4399Exception("未能登录移动端 4399 账号，超过最大次数");
        }
        CookieContainer cookies = new();
        using var client = new RestClient(NativeHttpHandlerFactory.CreateOptions(cookies));
        RestRequest request = new RestRequest("https://m.4399api.com/openapiv2/oauth.html", Method.Post).AddParameter("usernames", username).AddParameter("top_bar", "1").AddParameter("state", "")
            .AddParameter("device", JsonSerializer.Serialize(device));
        var request2 = new RestRequest((await client.ExecuteAsync<EntityCom4399Response<EntityCom4399OAuth>>(request)).EnsureSuccessStatusCode(607, "未能登录移动端 4399 账号").LoginUrl);
        var text = (await client.ExecuteAsync(request2, default)).EnsureSuccessStatusCode("未能登录移动端 4399 账号");
        ThrowIfError(text);
        var value = text.Substring("\"client_id\" value=\"", "\"/>");
        var value2 = text.Substring("\"state\" value=\"", "\"/>");
        RestRequest request3 = new RestRequest("https://ptlogin.4399.com/oauth2/loginAndAuthorize.do", Method.Post).AddQueryParameter("channel", "").AddQueryParameter("sdk", "op").AddQueryParameter("sdk_version", sdkVersion)
            .AddParameter("isInputRealname", "false")
            .AddParameter("isValidRealname", "true")
            .AddParameter("sec", "1")
            .AddParameter("password", CryptoJsAes.Encrypt(password))
            .AddParameter("username", username)
            .AddParameter("css", "")
            .AddParameter("show_close_button", "")
            .AddParameter("response_type", "TOKEN")
            .AddParameter("client_id", value)
            .AddParameter("show_4399", "")
            .AddParameter("username_history", username.ToLowerInvariant())
            .AddParameter("uid", "")
            .AddParameter("expand_ext_login_list", "")
            .AddParameter("ref", JsonSerializer.Serialize(new EntityCom4399Ref(device.GameKey)))
            .AddParameter("autoCreateAccount", "")
            .AddParameter("scope", "basic")
            .AddParameter("bizId", "2100001792")
            .AddParameter("state", value2)
            .AddParameter("show_ext_login", "")
            .AddParameter("reg_mode", "reg_phone")
            .AddParameter("show_back_button", "")
            .AddParameter("auto_scroll", "")
            .AddParameter("access_token", "")
            .AddParameter("show_forget_password", "")
            .AddParameter("auth_action", "ORILOGIN")
            .AddParameter("game_key", device.GameKey)
            .AddParameter("redirect_uri", "https://m.4399api.com/openapi/oauth-callback.html?gamekey=44770")
            .AddParameter("show_topbar", "false")
            .AddParameter("aid", "")
            .AddParameter("cid", "");
        if (captchaCode != null)
        {
            request3.AddParameter("captcha", captchaCode);
        }
        if (captchaId != null)
        {
            request3.AddParameter("captcha_id", captchaId);
        }
        var text2 = (await client.ExecuteAsync(request3, default)).EnsureSuccessStatusCode();
        if (text2.Contains("验证码"))
        {
            var sessionId = text2.Substring("name=\"captcha_id\" value=\"", "\"/>");
            return await LoginAsync(username, password, retry + 1, await Pc4399Captcha.Solve(sessionId, client), sessionId);
        }
        ThrowIfError(text2);
        var entityCom4399Response = JsonSerializer.Deserialize<EntityCom4399Response<EntityCom4399Authorize>>(text2);
        if (entityCom4399Response == null)
        {
            throw new Com4399Exception("未能登录移动端 4399 账号，服务端没有发送数据");
        }
        if (entityCom4399Response.Code != 100)
        {
            throw new Com4399Exception("未能登录移动端 4399 账号，" + entityCom4399Response.Message);
        }
        if (entityCom4399Response.Result == null)
        {
            throw new Com4399Exception("未能登录移动端 4399 账号，服务端没有发送验证数据");
        }
        return JsonHelper.Serialize(new EntityLoginOtpDto
        {
            Json = new Entity4399SAuth
            {
                AppChannel = "4399com",
                LoginChannel = "4399com",
                SdkVersion = "3.12.2",
                SdkUserId = entityCom4399Response.Result.UserId.ToString(),
                SessionId = entityCom4399Response.Result.State,
                UniqueDeviceId = "e7865bcd670cc41e"
            }
        });
    }

    private static void ThrowIfError(string content)
    {
        var text = content.Substring("id=\"login_err_msg\">", "</p>").Replace("\n", "").Trim();
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        Logger.Warning("Com4399Exception detect {Message}", text);
        throw new Com4399Exception(text);
    }
}
