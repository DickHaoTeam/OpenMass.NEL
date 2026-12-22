using System.Net.Http;
using RestSharp;

namespace Mass.Application.Extensions;

public static class RestResponseExtensions
{
    public static string EnsureSuccessStatusCode(this RestResponse response, string? message = null, bool checkCode = true)
    {
        response.EnsureInternal(message, response.Content == null, checkCode);
        return response.Content!;
    }

    public static T EnsureSuccessStatusCode<T>(this RestResponse<T> response, string? message = null, bool checkCode = true)
    {
        response.EnsureInternal(message, response.Data == null, checkCode);
        return response.Data!;
    }

    private static void EnsureInternal(this RestResponseBase response, string? message, bool isNull, bool checkCode)
    {
        if (response.StatusCode != 0 && (response.ResponseStatus == ResponseStatus.Completed || response.ResponseStatus == ResponseStatus.Error))
        {
            if (!checkCode || response.IsSuccessStatusCode)
            {
                if (!isNull)
                {
                    return;
                }
                throw new HttpRequestException(message + (string.IsNullOrEmpty(message) ? "" : "，") + "未能解析服务端返回数据", response.ErrorException);
            }
            var text = $"HTTP {(int)response.StatusCode} {response.StatusCode}";
            if (message == null)
            {
                throw new HttpRequestException("请求失败，" + text);
            }
            throw new HttpRequestException(message + "，" + text);
        }
        if (response.ErrorException == null)
        {
            var text2 = response.ResponseStatus switch
            {
                ResponseStatus.TimedOut => "连接超时",
                ResponseStatus.Aborted => "连接中止",
                _ => "未知错误",
            };
            if (message == null)
            {
                throw new HttpRequestException("请求失败，" + text2);
            }
            throw new HttpRequestException(message + "，" + text2);
        }
        if (message == null)
        {
            throw response.ErrorException;
        }
        throw new HttpRequestException(message, response.ErrorException);
    }
}
