using Mass.Application.Extensions;
using Mass.Game.Launcher.Entities.Fever;
using Mass.Game.Launcher.Exceptions;
using RestSharp;

namespace Mass.Game.Launcher.Extensions;

public static class RestResponseExtensions
{
    public static T EnsureSuccessStatusCode<T>(this RestResponse<EntityFeverResponse<T>> response)
    {
        EntityFeverResponse<T> entityFeverResponse = Mass.Application.Extensions.RestResponseExtensions.EnsureSuccessStatusCode(response);
        if (entityFeverResponse.Code != 200)
        {
            throw new FeverException(entityFeverResponse.Message);
        }
        return entityFeverResponse.Data;
    }
}
