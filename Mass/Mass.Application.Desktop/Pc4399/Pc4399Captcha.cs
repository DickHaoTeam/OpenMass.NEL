using System.Threading.Tasks;
using Mass.Application.Exceptions;
using Mass.Application.Services;
using Mass.Domain.ValueObjects;
using RestSharp;

namespace Mass.Application.Desktop.Pc4399;

public static class Pc4399Captcha
{
    public static async Task<string?> Solve(string sessionId, IRestClient client)
    {
        try
        {
            Pc4399.Logger.Information("Solving captcha {CaptchaId}.", sessionId);
            var captcha = await client.DownloadDataAsync(new RestRequest("https://ptlogin.4399.com/ptlogin/captcha.do?captchaId=" + sessionId));
            if (captcha == null) return null;
            var text = await MassService.Instance.SolveCaptchaAsync(0, captcha);
            Pc4399.Logger.Information("Solved captcha {CaptchaId} result {CaptchaResult}.", sessionId, text);
            return text;
        }
        catch (MassException ex)
        {
            if (ex.Response.ResultCode != EnumMassStatus.Failed)
            {
                throw;
            }
        }
        return null;
    }
}
