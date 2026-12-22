using Mass.Application.Mobile.Helpers;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using RestSharp;

namespace Mass.Application.Mobile.Extensions;

public static class RestRequestExtensions
{
    public static RestRequest AddMobileEncryptParameter(this RestRequest request, object body)
 => request.AddMobileEncryptParameter(JsonHelper.Serialize(body));

    public static RestRequest AddMobileEncryptParameter(this RestRequest request, string body)
 => request.AddParameter("application/json", HttpHelper.Encrypt(body).ToHex(), ParameterType.RequestBody);
}
