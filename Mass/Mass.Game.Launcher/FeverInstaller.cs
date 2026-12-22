using System;
using System.Net;
using System.Threading.Tasks;
using Mass.Application.Extensions;
using Mass.Common.Helpers;
using Mass.Game.Launcher.Entities.Fever;
using Mass.Game.Launcher.Extensions;
using RestSharp;

namespace Mass.Game.Launcher;

public class FeverInstaller(string feverVersion, string appId, string appVersion) : IDisposable
{
    public static FeverInstaller McBedrock { get; } = new FeverInstaller("1.18.30.11", "81", "1");

    private RestClient Client { get; } = new RestClient(new RestClientOptions
    {
        UserAgent = "a50_manager_E9jGg8q0",
        AutomaticDecompression = (DecompressionMethods.GZip | DecompressionMethods.Deflate)
    });

    public void Dispose()
    {
        Client.Dispose();
    }

    public async Task InstallAsync()
    {
        await GetFeverManifestAsync(await GetFeverManifestInfoAsync(await GetFeverAppVersionAsync()));
    }

    private async Task<EntityFeverManifest> GetFeverManifestAsync(object info)
    {
        return (await Client.ExecuteAsync<EntityFeverManifest>(new RestRequest(((EntityFeverManifestInfo)info).ManifestUrl))).EnsureSuccessStatusCode();
    }

    private async Task<EntityFeverManifestInfo> GetFeverManifestInfoAsync(object version)
    {
        return await FeverRequest<EntityFeverManifestInfo>(new RestRequest("https://loadingbaycn.webapp.163.com/app/v1/file_distribution_v2/manifest_url").AddQueryParameter("app_content_id", ((EntityFeverAppVersion)version).AppContentId).AddQueryParameter("app_version", "w" + feverVersion).AddQueryParameter("device_id", RandomHelper.GetHex(6).Replace("-", ":"))
            .AddQueryParameter("is_ssd", "1")
            .AddQueryParameter("target_version", ((EntityFeverAppVersion)version).VersionCode));
    }

    private async Task<EntityFeverAppVersion> GetFeverAppVersionAsync()
    {
        return (await FeverRequest<EntityFeverApp>(new RestRequest("https://loadingbaycn.webapp.163.com/app/v1/file_distribution/download_app").AddQueryParameter("app_id", appId).AddQueryParameter("version", appVersion))).MainContent;
    }

    private async Task<T> FeverRequest<T>(RestRequest request)
 => (await Client.ExecuteAsync<EntityFeverResponse<T>>(request)).EnsureSuccessStatusCode();
}
