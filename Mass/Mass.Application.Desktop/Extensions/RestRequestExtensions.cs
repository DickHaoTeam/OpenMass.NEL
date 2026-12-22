using System.Text;
using Mass.Application.Desktop.Helpers;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using RestSharp;

namespace Mass.Application.Desktop.Extensions;

public static class RestRequestExtensions
{
    public static RestRequest AddDesktopEncryptParameter(this RestRequest request, object body)
 => request.AddDesktopEncryptParameter(JsonHelper.Serialize(body));

    public static RestRequest AddDesktopEncryptParameter(this RestRequest request, string body)
 => request.AddParameter("application/json", HttpHelper.Encrypt(body), ParameterType.RequestBody);

    public static RestRequest AddNeteaseHeaders(this RestRequest request, string userId, string userToken, string body, bool hexEncode = false)
    {
        var text = TokenHelper.ComputeDynamicToken(request.Resource, body, userToken);
        if (!hexEncode)
        {
            request.AddHeader("user-id", userId);
        }
        else
        {
            text = Encoding.ASCII.GetBytes(text).ToHex(toUpper: true);
        }
        return request.AddHeader("user-token", text);
    }
}
