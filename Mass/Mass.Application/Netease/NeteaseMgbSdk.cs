using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Mass.Application.Constants;
using Mass.Application.Extensions;
using Mass.Common.Extensions;
using Mass.Domain.Entities.Netease;
using RestSharp;
using Serilog;

namespace Mass.Application.Netease;

public partial class NeteaseMgbSdk(bool isDesktop)
{
    private readonly RestClient _client = new(new RestClientOptions(UrlStore.MgbSdkUrl)
    {
        UserAgent = (isDesktop ? null : HeaderStore.MgbSdkHeader)
    });

    private static ILogger Logger { get; } = Log.Logger.Category("MgbSdk");

    public static NeteaseMgbSdk Desktop { get; } = new NeteaseMgbSdk(isDesktop: true);

    public static NeteaseMgbSdk Mobile { get; } = new NeteaseMgbSdk(isDesktop: false);

    public async Task<EntityMgbSdk> AuthSessionAsync(object sAuth)
    {
        EntityMgbSdk entityMgbSdk = (await _client.ExecuteAsync<EntityMgbSdk>(new RestRequest("/x19/sdk/uni_sauth", Method.Post).AddJsonBody(sAuth))).EnsureSuccessStatusCode("未能通过 MgbSdk 认证");
        if (entityMgbSdk.Code != 200)
        {
            throw new HttpRequestException("未能通过 MgbSdk 认证，" + NtsdkRegex().Replace(entityMgbSdk.Reason, string.Empty));
        }
        Logger.Debug("Successfully authenticated via MgbSdk.");
        return entityMgbSdk;
    }

    [GeneratedRegex("<ntsdk.*?</ntsdk>", RegexOptions.Singleline)]
    private static partial Regex NtsdkRegex();
}
