using System;
using System.Net.Http;
using System.Text.Json;
using Mass.Application.Extensions;
using Mass.Domain.Desktop.Entities;
using Mass.Domain.Entities.Netease;
using RestSharp;

namespace Mass.Application.Desktop.Extensions;

public static class RestResponseExtensions
{
    public static T EnsureSuccessStatusCode<T>(this RestResponse<Entity<T>> response, string? message = null)
    {
        Entity<T> entity = Mass.Application.Extensions.RestResponseExtensions.EnsureSuccessStatusCode(response, message);
        if (entity.Code != 0)
        {
            var text = message + "，" + entity.Message;
            if (typeof(T) == typeof(EntityAuthenticationOtp))
            {
                try
                {
                    var entityAuthenticationBan = JsonSerializer.Deserialize<EntityAuthenticationBan>(entity.Details);
                    if (entityAuthenticationBan != null)
                        text += $"，封禁类型：{entityAuthenticationBan.BanMessage}，封禁至 {entityAuthenticationBan.BanTo:yyyy-MM-dd HH:mm}";
                }
                catch (Exception exception)
                {
                    NeteaseDesktop.Logger.Warning(exception, "Unable to deserialize ban details.");
                }
            }
            else
            {
                text = text + " " + entity.Details;
            }
            throw new HttpRequestException(text);
        }
        if (entity.Data == null)
        {
            throw new HttpRequestException(message);
        }
        return entity.Data;
    }
}
