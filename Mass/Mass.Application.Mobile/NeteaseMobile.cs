using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Extensions;
using Mass.Application.Mobile.Constants;
using Mass.Application.Mobile.Extensions;
using Mass.Application.Models;
using Mass.Application.Netease;
using Mass.Application.Services;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities;
using Mass.Domain.Entities.Netease;
using Mass.Domain.Mobile.Entities;
using Mass.Domain.Mobile.Entities.Game;
using Mass.Domain.Mobile.Entities.SAuth;
using RestSharp;
using Serilog;

namespace Mass.Application.Mobile;

public class NeteaseMobile : IDisposable
{
    public EntityLinkServer[] LinkServers = [];

    public string NeteaseVersion = MobileHeaderStore.DefaultNeteaseVersion;

    internal readonly RestClient Client = new(new RestClientOptions(MobileUrlStore.WebServerUrl)
    {
        UserAgent = MobileHeaderStore.DefaultUserAgent
    });

    private static ILogger Logger { get; } = Log.Logger.Category("Mobile");

    public static NeteaseMobile Instance { get; } = new();

    public bool HasSession(string userId)
 => Mass.Application.Netease.Netease.Sessions.ContainsKey(userId);

    public MobileSession GetSession(string userId)
 => TryGetSession(userId) ?? throw new InvalidOperationException("暂未登录 " + userId);

    public MobileSession? TryGetSession(string userId)
 => Mass.Application.Netease.Netease.Sessions.GetValueOrDefault(userId) as MobileSession;

    public async Task InitAsync()
    {
        using var client = new HttpClient();
        LinkServers = (await client.GetFromJsonAsync<EntityLinkServer[]>(MobileUrlStore.LinkServerUrl)) ?? throw new ApplicationException("未能获取验证服务器列表");
    }

    public async Task<MobileSession> LoginAsync(string cookies)
    {
        Mass.Domain.Mobile.Entities.EntityLoginOtpDto? entityLoginOtpDto;
        try
        {
            entityLoginOtpDto = JsonSerializer.Deserialize<Mass.Domain.Mobile.Entities.EntityLoginOtpDto>(cookies);
            if (entityLoginOtpDto == null)
            {
                throw new NullReferenceException("Cookies为空");
            }
        }
        catch (Exception innerException)
        {
            throw new ArgumentException("未能解析Cookies", innerException);
        }
        return await LoginAsync(entityLoginOtpDto);
    }

    private async Task<MobileSession> LoginAsync(Mass.Domain.Mobile.Entities.EntityLoginOtpDto dto)
    {
        EntitySAuth sAuth = dto.Json;
        EntityMgbSdk mgbSdk = await NeteaseMgbSdk.Mobile.AuthSessionAsync(sAuth);
        if (Mass.Application.Netease.Netease.AccountIdDic.TryGetValue(mgbSdk.Aid, out var value) && TryGetSession(value) is MobileSession existing)
        {
            return existing;
        }
        var text = Guid.NewGuid().ToString();
        var message = $"{sAuth.PatchInfo.EngineVersion}{sAuth.PatchInfo.EngineHash}{sAuth.PatchInfo.PatchVersion}{sAuth.PatchInfo.PatchHash}{text}";
        EntityAuthenticationOtp entityAuthenticationOtp = await PeAuthenticationAsync(new EntityPeAuthenticationDto
        {
            EngineVersion = sAuth.PatchInfo.EngineVersion,
            Message = message,
            PatchVersion = sAuth.PatchInfo.PatchVersion,
            SaData = new EntityPeAuthenticationDetail
            {
                AppChannel = sAuth.AppChannel,
                AppVersion = sAuth.PatchInfo.PatchVersion,
                FirstUniqueDeviceId = sAuth.UniqueDeviceId,
                SdkVersion = sAuth.SdkVersion,
                UniqueDeviceId = sAuth.UniqueDeviceId
            },
            SAuth = sAuth,
            Seed = text,
            Sign = await MassService.Instance.ComputeSignatureAsync(message)
        });
        Mass.Application.Netease.Netease.AccountIdDic[mgbSdk.Aid] = entityAuthenticationOtp.EntityId;
        MobileSession result = TryGetSession(entityAuthenticationOtp.EntityId) ?? new MobileSession(entityAuthenticationOtp.EntityId, entityAuthenticationOtp.Token)
        {
            PatchInfo = sAuth.PatchInfo
        };
        result.Token = entityAuthenticationOtp.Token;
        Mass.Application.Netease.Netease.Sessions[entityAuthenticationOtp.EntityId] = result;
        return result;
    }

    private async Task<EntityAuthenticationOtp> PeAuthenticationAsync(EntityPeAuthenticationDto dto)
    {
        EntityAuthenticationOtp entityAuthenticationOtp = (await Client.ExecuteMobileAsync<Entity<EntityAuthenticationOtp>>(new RestRequest(MobileUrlStore.CoreServerUrl + "/pe-authentication", Method.Post).AddMobileEncryptParameter(dto))).EnsureSuccessStatusCode("未能通过 Authentication 认证");
        Logger.Debug("Successfully authenticated via Authentication. UserId: {UserId}, Token: {Token}.", Convert.ToInt64(entityAuthenticationOtp.EntityId), entityAuthenticationOtp.Token);
        return entityAuthenticationOtp;
    }

    public async Task<string> AuthenticationAsync(string userId, string token, EntityAuthenticationDto dto)
    {
        var body = JsonHelper.Serialize(dto);
        var result = (await Client.ExecuteAsync(new RestRequest(MobileUrlStore.AuthServerUrl + "/authentication-v2", Method.Post).AddMobileEncryptParameter(body).AddNeteaseHeaders(userId, token, body, hexEncode: true))).EnsureSuccessStatusCode("未能通过 Authentication 认证");
        Logger.Debug("Successfully authenticated via Authentication.");
        return result;
    }

    public async Task<EntityAuthentication> AuthenticationV2Async(string userId, string token, EntityAuthenticationDto dto)
    {
        var body = JsonHelper.Serialize(dto);
        EntityAuthentication result = (await Client.ExecuteMobileAsync<EntityAuthentication>(new RestRequest(MobileUrlStore.AuthServerUrl + "/authentication-v2", Method.Post).AddMobileEncryptParameter(body).AddNeteaseHeaders(userId, token, body, hexEncode: true))).EnsureSuccessStatusCode("未能通过 Authentication V2 认证");
        Logger.Debug("Successfully authenticated via Authentication.");
        return result;
    }

    public async Task<Jwt<EntityEncryptionKeyHeader, EntityEncryptionKeyPayload>> GetEncryptionKeyAsync(string userId, string token, EntityGetEncryptionKeyDto dto)
    {
        var body = JsonHelper.Serialize(dto);
        return Jwt<EntityEncryptionKeyHeader, EntityEncryptionKeyPayload>.Parse((await Client.ExecuteMobileAsync<Entity<EntityEncryptionKey>>(new RestRequest(MobileUrlStore.ApiGatewayUrl + "/pe-game/get-encryption-key", Method.Post).AddMobileEncryptParameter(body).AddNeteaseHeaders(userId, token, body))).EnsureSuccessStatusCode("未能获取 Encryption Key").Jwt);
    }

    public void Dispose()
    {
        Client.Dispose();
        GC.SuppressFinalize(this);
    }
}
