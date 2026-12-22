using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Mass.Application.Mobile.Helpers;
using Mass.Common.Extensions;
using RestSharp;

namespace Mass.Application.Mobile.Extensions;

public static class RestClientExtensions
{
    public static async Task<RestResponse<T>> ExecuteMobileAsync<T>(this RestClient client, RestRequest request)
    {
        RestResponse restResponse = await client.ExecuteAsync(request);
        var restResponse2 = RestResponse<T>.FromResponse(restResponse);
        if (!restResponse.IsSuccessful || restResponse.Content == null)
        {
            return restResponse2;
        }
        try
        {
            var text = (restResponse2.Content = HttpHelper.DecryptLogin(restResponse.Content.HexToBytes()));
            restResponse2.RawBytes = Encoding.UTF8.GetBytes(text);
            var data = JsonSerializer.Deserialize<T>(text);
            restResponse2.Data = data;
        }
        catch (Exception ex)
        {
            restResponse2.ErrorException = ((restResponse2.ErrorException == null) ? ex : new AggregateException(restResponse2.ErrorException, ex));
        }
        return restResponse2;
    }
}
