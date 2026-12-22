using System;
using System.Collections.Specialized;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Mass.Application.Desktop.Exceptions;
using Mass.Application.Desktop.Http;
using Mass.Application.Extensions;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities;
using Mass.Domain.Desktop.Entities.Pc4399;
using Mass.Domain.Desktop.Entities.SAuth;
using RestSharp;
using Serilog;

namespace Mass.Application.Desktop.Pc4399;

public static class Pc4399
{
    public static ILogger Logger { get; } = Log.Logger.Category("4399PC");

    public static async Task RegisterAsync(string username, string password, string? name = null, string? idCard = null, IWebProxy? proxy = null)
    {
        var cookies = new CookieContainer();
        using var client = new RestClient(NativeHttpHandlerFactory.CreateOptions(cookies, proxy));
        var source = (await client.ExecuteAsync(new RestRequest("https://hm.baidu.com/hm.js?334aca66d28b3b338a76075366b2b9e8").AddHeader("accept", "*/*").AddHeader("accept-encoding", "gzip, deflate, br, zstd").AddHeader("accept-language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6")
            .AddHeader("cache-control", "no-cache")
            .AddHeader("connection", "keep-alive")
            .AddHeader("host", "hm.baidu.com")
            .AddHeader("pragma", "no-cache")
            .AddHeader("referer", "https://www.4399.com/")
            .AddHeader("sec-ch-ua", "\"Not;A=Brand\";v=\"8\", \"Chromium\";v=\"150\", \"Microsoft Edge\";v=\"150\"")
            .AddHeader("sec-ch-ua-mobile", "?0")
            .AddHeader("sec-ch-ua-platform", "\"Windows\"")
            .AddHeader("sec-fetch-dest", "script")
            .AddHeader("sec-fetch-mode", "no-cors")
            .AddHeader("sec-fetch-site", "cross-site")
            .AddHeader("sec-fetch-storage-access", "none")
            .AddHeader("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0"), default)).EnsureSuccessStatusCode("未能获取百度统计数据");
        var text = source.Substring("hca:'", "'");
        var text2 = source.Substring("id:\"", "\"");
        var num = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        cookies.Add(new Cookie("home4399", "yes", "/", "4399.com"));
        cookies.Add(new Cookie("UM_distinctid", UmDistinctIdGenerator.Generate("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0", 2048, 1152), "/", "4399.com"));
        cookies.Add(new Cookie("Hm_lvt_" + text2, num.ToString(), "/", "4399.com"));
        cookies.Add(new Cookie("Hm_lpvt_" + text2, num.ToString(), "/", "4399.com"));
        cookies.Add(new Cookie("HMACCOUNT", text, "/", "4399.com"));
        await client.ExecuteAsync(new RestRequest("https://hm.baidu.com/hm.gif?hca=" + text + "&cc=1&ck=1&cl=30-bit&ds=2048x1152&vl=1028&et=0&ja=0&ln=zh-cn&lo=0&rnd=70221511&si=334aca66d28b3b338a76075366b2b9e8&v=1.3.2&lv=1&sn=34678&r=0&ww=691&u=https%3A%2F%2Fwww.4399.com%2F&tt=%E5%B0%8F%E6%B8%B8%E6%88%8F%2C4399%E5%B0%8F%E6%B8%B8%E6%88%8F%2C%E5%B0%8F%E6%B8%B8%E6%88%8F%E5%A4%A7%E5%85%A8%2C%E5%8F%8C%E4%BA%BA%E5%B0%8F%E6%B8%B8%E6%88%8F%E5%A4%A7%E5%85%A8%20-%20www.4399.com").AddHeader("accept", "image/avif,image/webp,image/apng,image/svg+xml,image/*,*/*;q=0.8").AddHeader("accept-encoding", "gzip, deflate, br, zstd").AddHeader("accept-language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6")
            .AddHeader("cache-control", "no-cache")
            .AddHeader("connection", "keep-alive")
            .AddHeader("host", "hm.baidu.com")
            .AddHeader("pragma", "no-cache")
            .AddHeader("referer", "https://www.4399.com/")
            .AddHeader("sec-ch-ua", "\"Not;A=Brand\";v=\"8\", \"Chromium\";v=\"150\", \"Microsoft Edge\";v=\"150\"")
            .AddHeader("sec-ch-ua-mobile", "?0")
            .AddHeader("sec-ch-ua-platform", "\"Windows\"")
            .AddHeader("sec-fetch-dest", "image")
            .AddHeader("sec-fetch-mode", "no-cors")
            .AddHeader("sec-fetch-site", "cross-site")
            .AddHeader("sec-fetch-storage-access", "none")
            .AddHeader("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0"), default);
        var needValidate = !string.IsNullOrWhiteSpace(name);
        var flag2 = !string.IsNullOrWhiteSpace(idCard);
        if (needValidate != flag2)
        {
            throw new ArgumentException("姓名和身份证号必须同时提供。");
        }
        var regIdcard = needValidate ? "true" : "false";
        var fcmFakeValidate = needValidate ? "false" : "true";
        var regFrameUrl = $"https://ptlogin.4399.com/ptlogin/regFrame.do?regMode=reg_normal&postLoginHandler=default&bizId=&redirectUrl=&displayMode=popup&css=%2F%2Fwww.4399.com%2Fcss%2F4399_index_skin.css&appId=www_home&gameId=&noEmail=false&regIdcard={regIdcard}&autoLogin=true&cid=&aid=&ref=&level=4&mainDivId=popup_reg_div&includeFcmInfo=false&externalLogin=qq&fcmFakeValidate={fcmFakeValidate}&expandFcmInput=true&userNameLabel=4399%E7%94%A8%E6%88%B7%E5%90%8D&userNameTip=%E8%AF%B7%E8%BE%93%E5%85%A54399%E7%94%A8%E6%88%B7%E5%90%8D&welcomeTip=%E6%AC%A2%E8%BF%8E%E5%9B%9E%E5%88%B04399&v={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}&iframeId=popup_reg_frame";
        var content = (await client.ExecuteAsync(new RestRequest(regFrameUrl).AddHeader("accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.7").AddHeader("accept-encoding", "gzip, deflate, br, zstd").AddHeader("accept-language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6")
            .AddHeader("cache-control", "no-cache")
            .AddHeader("pragma", "no-cache")
            .AddHeader("priority", "u=0, i")
            .AddHeader("referer", "https://www.4399.com/")
            .AddHeader("sec-ch-ua", "\"Not;A=Brand\";v=\"8\", \"Chromium\";v=\"150\", \"Microsoft Edge\";v=\"150\"")
            .AddHeader("sec-ch-ua-mobile", "?0")
            .AddHeader("sec-ch-ua-platform", "\"Windows\"")
            .AddHeader("sec-fetch-dest", "iframe")
            .AddHeader("sec-fetch-mode", "navigate")
            .AddHeader("sec-fetch-site", "same-site")
            .AddHeader("sec-fetch-user", "?1")
            .AddHeader("upgrade-insecure-requests", "1")
            .AddHeader("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0"), default)).EnsureSuccessStatusCode();
        var captchaId = ExtractCaptchaId(content);
        var i = 0;
        while (i < 5)
        {
            RestRequest registerRequest = new RestRequest("https://ptlogin.4399.com/ptlogin/register.do", Method.Post).AddHeader("accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.7").AddHeader("accept-encoding", "gzip, deflate, br, zstd").AddHeader("accept-language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6")
                .AddHeader("cache-control", "no-cache")
                .AddHeader("origin", "https://ptlogin.4399.com")
                .AddHeader("pragma", "no-cache")
                .AddHeader("priority", "u=0, i")
                .AddHeader("referer", regFrameUrl)
                .AddHeader("sec-ch-ua", "\"Not;A=Brand\";v=\"8\", \"Chromium\";v=\"150\", \"Microsoft Edge\";v=\"150\"")
                .AddHeader("sec-ch-ua-mobile", "?0")
                .AddHeader("sec-ch-ua-platform", "\"Windows\"")
                .AddHeader("sec-fetch-dest", "iframe")
                .AddHeader("sec-fetch-mode", "navigate")
                .AddHeader("sec-fetch-site", "same-origin")
                .AddHeader("sec-fetch-user", "?1")
                .AddHeader("upgrade-insecure-requests", "1")
                .AddHeader("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0")
                .AddParameter("postLoginHandler", "default")
                .AddParameter("displayMode", "popup")
                .AddParameter("bizId", "")
                .AddParameter("appId", "www_home")
                .AddParameter("gameId", "")
                .AddParameter("cid", "")
                .AddParameter("externalLogin", "qq")
                .AddParameter("aid", "")
                .AddParameter("ref", "")
                .AddParameter("css", "//www.4399.com/css/4399_index_skin.css")
                .AddParameter("redirectUrl", "")
                .AddParameter("regMode", "reg_normal");
            if (!string.IsNullOrEmpty(captchaId))
            {
                var value = await Pc4399Captcha.Solve(captchaId, client);
                registerRequest.AddParameter("sessionId", captchaId).AddParameter("inputCaptcha", value);
            }
            registerRequest.AddParameter("regIdcard", regIdcard).AddParameter("noEmail", "").AddParameter("crossDomainIFrame", "")
                .AddParameter("crossDomainUrl", "")
                .AddParameter("mainDivId", "popup_reg_div")
                .AddParameter("showRegInfo", "true")
                .AddParameter("includeFcmInfo", "false")
                .AddParameter("expandFcmInput", "true")
                .AddParameter("fcmFakeValidate", fcmFakeValidate);
            if (needValidate)
            {
                registerRequest.AddParameter("realnameValidate", "true");
            }
            registerRequest.AddParameter("userNameLabel", "4399用户名").AddParameter("level", "4").AddParameter("sec", "1")
                .AddParameter("password", CryptoJsAes.Encrypt(password))
                .AddParameter("passwordveri", CryptoJsAes.Encrypt(password))
                .AddParameter("iframeId", "popup_reg_frame");
            if (needValidate)
            {
                registerRequest.AddParameter("realname", CryptoJsAes.Encrypt(name!)).AddParameter("idcard", CryptoJsAes.Encrypt(idCard!));
            }
            registerRequest.AddParameter("username", username).AddParameter("email", "");
            registerRequest.AddParameter("reg_eula_agree", "on").AddParameter("autoLogin", "on");
            var text3 = (await client.ExecuteAsync(registerRequest, default)).EnsureSuccessStatusCode("未能注册 4399 账号");
            if (text3.Contains("注册成功"))
            {
                return;
            }
            if (text3.Contains("验证码错误"))
            {
                i++;
                continue;
            }
            if (text3.Contains("请稍后再试"))
            {
                throw new Pc4399Exception("当前 IP 注册过于频繁");
            }
            var text4 = text3.Substring("<div id=\"Msg\" class=\"login_hor login_err_tip\">", "</div>").Replace("\n", "").Trim();
            if (string.IsNullOrEmpty(text4))
            {
                text4 = "未能注册 4399 账号，未知错误";
            }
            throw new Pc4399Exception(text4);
        }
        throw new Pc4399Exception("达到最大次数限制");
    }

    public static async Task<string> LoginAsync(string username, string password)
 => await LoginAsync(username, password, 0);

    public static async Task BindIdentityInformation(string username, string password, string name, string idCard, IWebProxy? proxy = null)
    {
        var cookies = new CookieContainer();
        using var client = new RestClient(NativeHttpHandlerFactory.CreateOptions(cookies, proxy));
        var loginFrameVersion = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var loginFrameReferer = $"https://ptlogin.4399.com/ptlogin/loginFrame.do?postLoginHandler=default&redirectUrl=&displayMode=popup&css=%2F%2Fwww.4399.com%2Fcss%2F4399_index_skin.css&bizId=&appId=www_home&gameId=&username=&externalLogin=qq&password=&mainDivId=popup_login_div&autoLogin=true&includeFcmInfo=false&qrLogin=true&userNameLabel=4399%E7%94%A8%E6%88%B7%E5%90%8D&userNameTip=%E8%AF%B7%E8%BE%93%E5%85%A54399%E7%94%A8%E6%88%B7%E5%90%8D&welcomeTip=%E6%AC%A2%E8%BF%8E%E5%9B%9E%E5%88%B04399&level=0&regLevel=4&iframeId=popup_login_frame&v={loginFrameVersion}";
        var source = (await client.ExecuteAsync(new RestRequest("https://hm.baidu.com/hm.js?334aca66d28b3b338a76075366b2b9e8").AddHeader("accept", "*/*").AddHeader("accept-encoding", "gzip, deflate, br, zstd").AddHeader("accept-language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6")
            .AddHeader("cache-control", "no-cache")
            .AddHeader("connection", "keep-alive")
            .AddHeader("host", "hm.baidu.com")
            .AddHeader("pragma", "no-cache")
            .AddHeader("referer", "https://www.4399.com/")
            .AddHeader("sec-ch-ua", "\"Not;A=Brand\";v=\"8\", \"Chromium\";v=\"150\", \"Microsoft Edge\";v=\"150\"")
            .AddHeader("sec-ch-ua-mobile", "?0")
            .AddHeader("sec-ch-ua-platform", "\"Windows\"")
            .AddHeader("sec-fetch-dest", "script")
            .AddHeader("sec-fetch-mode", "no-cors")
            .AddHeader("sec-fetch-site", "cross-site")
            .AddHeader("sec-fetch-storage-access", "none")
            .AddHeader("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0"), default)).EnsureSuccessStatusCode("未能获取百度统计数据");
        var value = source.Substring("hca:'", "'");
        var text = source.Substring("id:\"", "\"");
        var value2 = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        cookies.Add(new Cookie("home4399", "yes", "/", "4399.com"));
        cookies.Add(new Cookie("UM_distinctid", UmDistinctIdGenerator.Generate("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0", 2048, 1152), "/", "4399.com"));
        cookies.Add(new Cookie("Hm_lvt_" + text, value2, "/", "4399.com"));
        cookies.Add(new Cookie("Hm_lpvt_" + text, value2, "/", "4399.com"));
        cookies.Add(new Cookie("HMACCOUNT", value, "/", "4399.com"));
        var content = (await client.ExecuteAsync(new RestRequest("https://ptlogin.4399.com/ptlogin/loginFrame.do").AddParameter("postLoginHandler", "default").AddParameter("redirectUrl", "").AddParameter("displayMode", "popup")
            .AddParameter("css", "//www.4399.com/css/4399_index_skin.css")
            .AddParameter("bizId", "")
            .AddParameter("appId", "www_home")
            .AddParameter("gameId", "")
            .AddParameter("username", "")
            .AddParameter("externalLogin", "qq")
            .AddParameter("password", "")
            .AddParameter("mainDivId", "popup_login_div")
            .AddParameter("autoLogin", "true")
            .AddParameter("includeFcmInfo", "false")
            .AddParameter("qrLogin", "true")
            .AddParameter("userNameLabel", "4399用户名")
            .AddParameter("userNameTip", "请输入4399用户名")
            .AddParameter("welcomeTip", "欢迎回到4399")
            .AddParameter("level", "0")
            .AddParameter("regLevel", "4")
            .AddParameter("iframeId", "popup_login_frame")
            .AddParameter("v", loginFrameVersion)
            .AddHeader("accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.7")
            .AddHeader("accept-language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6")
            .AddHeader("cache-control", "no-cache")
            .AddHeader("pragma", "no-cache")
            .AddHeader("priority", "u=0, i")
            .AddHeader("referer", "https://www.4399.com/")
            .AddHeader("sec-ch-ua", "\"Not=A?Brand\";v=\"99\", \"Microsoft Edge\";v=\"151\", \"Chromium\";v=\"151\"")
            .AddHeader("sec-ch-ua-mobile", "?0")
            .AddHeader("sec-ch-ua-platform", "\"Windows\"")
            .AddHeader("sec-fetch-dest", "iframe")
            .AddHeader("sec-fetch-mode", "navigate")
            .AddHeader("sec-fetch-site", "same-site")
            .AddHeader("sec-fetch-user", "?1")
            .AddHeader("upgrade-insecure-requests", "1")
            .AddHeader("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0"), default)).EnsureSuccessStatusCode("未能获取 4399 登录页");
        var captchaId = ExtractCaptchaId(content);
        var i = 0;
        string text2;
        while (true)
        {
            if (i >= 5)
            {
                return;
            }
            RestRequest loginRequest = new RestRequest("https://ptlogin.4399.com/ptlogin/login.do?v=1", Method.Post).AddHeader("accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.7").AddHeader("accept-language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6").AddHeader("cache-control", "no-cache")
                .AddHeader("content-type", "application/x-www-form-urlencoded")
                .AddHeader("origin", "https://ptlogin.4399.com")
                .AddHeader("pragma", "no-cache")
                .AddHeader("priority", "u=0, i")
                .AddHeader("referer", loginFrameReferer)
                .AddHeader("sec-ch-ua", "\"Not=A?Brand\";v=\"99\", \"Microsoft Edge\";v=\"151\", \"Chromium\";v=\"151\"")
                .AddHeader("sec-ch-ua-mobile", "?0")
                .AddHeader("sec-ch-ua-platform", "\"Windows\"")
                .AddHeader("sec-fetch-dest", "iframe")
                .AddHeader("sec-fetch-mode", "navigate")
                .AddHeader("sec-fetch-site", "same-origin")
                .AddHeader("sec-fetch-user", "?1")
                .AddHeader("upgrade-insecure-requests", "1")
                .AddHeader("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0")
                .AddParameter("loginFrom", "uframe")
                .AddParameter("postLoginHandler", "default")
                .AddParameter("layoutSelfAdapting", "true")
                .AddParameter("externalLogin", "qq")
                .AddParameter("displayMode", "popup")
                .AddParameter("layout", "vertical")
                .AddParameter("bizId", "")
                .AddParameter("appId", "www_home")
                .AddParameter("gameId", "")
                .AddParameter("css", "//www.4399.com/css/4399_index_skin.css")
                .AddParameter("redirectUrl", "")
                .AddParameter("mainDivId", "popup_login_div")
                .AddParameter("includeFcmInfo", "false")
                .AddParameter("level", "0")
                .AddParameter("regLevel", "4")
                .AddParameter("userNameLabel", "4399用户名")
                .AddParameter("userNameTip", "请输入4399用户名")
                .AddParameter("welcomeTip", "欢迎回到4399")
                .AddParameter("sec", "1")
                .AddParameter("password", CryptoJsAes.Encrypt(password))
                .AddParameter("iframeId", "popup_login_frame")
                .AddParameter("username", username)
                .AddParameter("autoLogin", "on");
            if (!string.IsNullOrEmpty(captchaId))
            {
                var value3 = await Pc4399Captcha.Solve(captchaId, client);
                loginRequest.AddParameter("sessionId", captchaId).AddParameter("inputCaptcha", value3);
            }
            text2 = (await client.ExecuteAsync(loginRequest, default)).EnsureSuccessStatusCode("未能登录 4399 账号");
            if (text2.Contains("<div id=\"Msg\" class=\"login_hor login_err_tip\"></div>") || text2.Contains("验证码错误"))
            {
                i++;
                continue;
            }
            break;
        }
        if (text2.Contains("<div id=\"Msg\" class=\"login_hor login_err_tip\">"))
        {
            throw new Pc4399Exception(text2.Substring("<div id=\"Msg\" class=\"login_hor login_err_tip\">\r\n\t\t\t\t\t\t\t\t\t", "\r\n\t\t\t\t\t\t\t\t</div>").Trim());
        }
        var num2 = int.Parse((await client.ExecuteAsync(new RestRequest("https://ptlogin.4399.com/ptlogin/setIdcardAndRealname.do", Method.Post).AddParameter("needValidate", "true").AddParameter("realname", CryptoJsAes.Encrypt(name)).AddParameter("idcard", CryptoJsAes.Encrypt(idCard))
            .AddParameter("appid", "www_home")
            .AddParameter("sec", 1)
            .AddParameter("bizId", "")
            .AddParameter("gameId", "")
            .AddParameter("isReg", "false")
            .AddHeader("accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.7")
            .AddHeader("accept-language", "zh-CN,zh;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6")
            .AddHeader("cache-control", "no-cache")
            .AddHeader("pragma", "no-cache")
            .AddHeader("priority", "u=0, i")
            .AddHeader("referer", "https://www.4399.com/")
            .AddHeader("sec-ch-ua", "\"Not=A?Brand\";v=\"99\", \"Microsoft Edge\";v=\"151\", \"Chromium\";v=\"151\"")
            .AddHeader("sec-ch-ua-mobile", "?0")
            .AddHeader("sec-ch-ua-platform", "\"Windows\"")
            .AddHeader("sec-fetch-dest", "iframe")
            .AddHeader("sec-fetch-mode", "navigate")
            .AddHeader("sec-fetch-site", "same-site")
            .AddHeader("sec-fetch-user", "?1")
            .AddHeader("upgrade-insecure-requests", "1")
            .AddHeader("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/150.0.0.0 Safari/537.36 Edg/150.0.0.0"), default)).EnsureSuccessStatusCode("未能绑定 4399 实名"));
        if (num2 > 300)
        {
            throw new Pc4399Exception(num2 switch
            {
                402 => "身份证实名账号数量超过时段限制~",
                3006 => "您还未登录~",
                605 => "监护人已授权账号不能修改实名信息~",
                603 => "同姓名实名过于频繁~",
                394 => "身份证实名账号数量超过限制~",
                309 => "身份证姓名不匹配，请重新认证",
                602 => "身份证实名账号数量超过当天限制~",
                313 => "监护人不得为未成年人~",
                3002 => "您已经验证过了~",
                3007 => "填写有错误~",
                375 => "该监护人授权的账号数量达到上限~",
                403 => "该姓名身份证提交验证过于频繁~",
                315 => "您之前提交的身份信息正在审核中~",
                379 => "身份证号码异常~",
                604 => "该姓名身份证提交验证过于频繁~",
                _ => $"其他错误，错误码（{num2}）~",
            });
        }
    }

    private static async Task<string> LoginAsync(string username, string password, int retry, string? captchaCode = null, string? captchaId = null)
    {
        if (retry > 10)
        {
            throw new Pc4399Exception("未能登录桌面端 4399 账号，超过最大次数");
        }
        var cookies = new CookieContainer();
        using var client = new RestClient(NativeHttpHandlerFactory.CreateOptions(cookies));
        client.AddDefaultHeader("Cookie", new Cookie("ptusertype", "kid_wdsj.4399_login").ToString());
        client.AddDefaultHeader("Cookie", new Cookie("phlogact", "l123456").ToString());
        client.AddDefaultHeader("Cookie", new Cookie("USESSIONID", Guid.NewGuid().ToString()).ToString());
        RestRequest request = new RestRequest("http://ptlogin.4399.com/ptlogin/login.do?v=1", Method.Post).AddParameter("postLoginHandler", "default").AddParameter("externalLogin", "qq").AddParameter("bizId", "2100001792")
            .AddParameter("appId", "kid_wdsj")
            .AddParameter("gameId", "wd")
            .AddParameter("sec", "1")
            .AddParameter("password", password)
            .AddParameter("username", username);
        if (captchaCode != null)
        {
            request.AddParameter("inputCaptcha", captchaCode);
        }
        if (captchaId != null)
        {
            request.AddParameter("sessionId", captchaId);
        }
        var text = (await client.ExecuteAsync(request, default)).EnsureSuccessStatusCode("未能登录桌面端 4399 账号");
        if (text.Contains("<div id=\"Msg\" class=\"login_hor login_err_tip\"></div>") || text.Contains("验证码错误"))
        {
            var sessionId = text.Substring("javascript:UniLoginChangPIC('", "');");
            return await LoginAsync(username, password, retry + 1, await Pc4399Captcha.Solve(sessionId, client), sessionId);
        }
        if (text.Contains("<div id=\"Msg\" class=\"login_hor login_err_tip\">"))
        {
            throw new Pc4399Exception(text.Substring("<div id=\"Msg\" class=\"login_hor login_err_tip\">\r\n\t\t\t\t\t\t\t\t\t", "\r\n\t\t\t\t\t\t\t\t</div>").Trim());
        }
        var text2 = cookies.GetAllCookies()["Uauth"]?.Value;
        if (text2 == null)
        {
            throw new Pc4399Exception("未能登录桌面端 4399 账号，未能获取Cookie");
        }
        var value = text2.Split('|')[4];
        RestResponse restResponse = await client.ExecuteAsync(new RestRequest("http://ptlogin.4399.com/ptlogin/checkKidLoginUserCookie.do", Method.Post).AddQueryParameter("appId", "kid_wdsj").AddQueryParameter("gameUrl", "http://cdn.h5wan.4399sj.com/microterminal-h5-frame?game_id=500352").AddQueryParameter("rand_time", value)
            .AddQueryParameter("nick", null)
            .AddQueryParameter("onLineStart", "false")
            .AddQueryParameter("show", "1")
            .AddQueryParameter("isCrossDomain", "1")
            .AddQueryParameter("retUrl", "http://ptlogin.4399.com/resource/ucenter.html"), default);
        restResponse.EnsureSuccessStatusCode("未能登录桌面端 4399 账号");
        Entity4399SdkInfo entity4399SdkInfo = (await client.ExecuteAsync<Entity4399SdkInfo>(new RestRequest("https://microgame.5054399.net/v2/service/sdk/info").AddQueryParameter("callback", "").AddQueryParameter("queryStr", restResponse.ResponseUri?.Query.TrimStart('?')))).EnsureSuccessStatusCode("未能登录桌面端 4399 账号");
        if (entity4399SdkInfo.Code != 10000)
        {
            throw new Pc4399Exception("未能登录桌面端 4399 账号，" + entity4399SdkInfo.Message);
        }
        NameValueCollection nameValueCollection = HttpUtility.ParseQueryString(entity4399SdkInfo.Data.SdkLoginData);
        var text3 = Guid.NewGuid().ToString("N").ToLowerInvariant();
        return JsonHelper.Serialize(new EntityLoginOtpDto
        {
            Json = new Entity4399SAuth
            {
                Timestamp = nameValueCollection["time"] ?? string.Empty,
                UserId = username.ToLowerInvariant(),
                SdkUserId = nameValueCollection["uid"] ?? string.Empty,
                SessionId = nameValueCollection["token"] ?? string.Empty,
                UniqueDeviceId = text3,
                DeviceId = text3
            }
        });
    }

    private static string ExtractCaptchaId(string content)
    {
        Match match = Regex.Match(content, "/ptlogin/captcha\\.do\\?captchaId=(?<id>[^\\\"'&<>\\s]+)", RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            return string.Empty;
        }
        return match.Groups["id"].Value;
    }
}
