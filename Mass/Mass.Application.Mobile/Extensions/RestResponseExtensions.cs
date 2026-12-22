using Mass.Application.Extensions;
using Mass.Application.Mobile.Exceptions;
using Mass.Domain.Mobile.Entities.Com4399;
using RestSharp;

namespace Mass.Application.Mobile.Extensions;

public static class RestResponseExtensions
{
    public static T EnsureSuccessStatusCode<T>(this RestResponse<EntityCom4399Response<T>> response, int code, string? message = null)
    {
        EntityCom4399Response<T> entityCom4399Response = response.EnsureSuccessStatusCode(message);
        if (entityCom4399Response.Code != code)
        {
            throw new Com4399Exception(message + ", " + entityCom4399Response.Message);
        }
        if (entityCom4399Response.Result == null)
        {
            throw new Com4399Exception(message);
        }
        return entityCom4399Response.Result;
    }
}
