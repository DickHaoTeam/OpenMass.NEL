using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop.Constants;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Extensions;
using Mass.Application.Netease;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities;
using Mass.Domain.Desktop.Entities.LanGame;
using Mass.Domain.Desktop.Entities.SAuth;
using Mass.Domain.Entities.Netease;
using RestSharp;
using Serilog;

namespace Mass.Application.Desktop;

public class NeteaseDesktop : IDisposable
{
    public EntityAuthServer[] AuthServers = [];

    public EntityTransferServer[] TransferServers = [];

    public string NeteaseVersion = DesktopHeaderStore.DefaultNeteaseVersion;

    public Dictionary<string, EntityJavaPatch> NeteasePatchList = [];

    public readonly RestClient Client = new(new RestClientOptions(DesktopUrlStore.WebServerUrl)
    {
        UserAgent = DesktopHeaderStore.DefaultUserAgent
    });

    private static readonly SemaphoreSlim PlayerSkinDownloadLock = new(1, 1);

    public static ILogger Logger { get; } = Log.Logger.Category("Desktop");

    public static NeteaseDesktop Instance { get; } = new();

    public bool HasSession(string userId)
 => Mass.Application.Netease.Netease.Sessions.ContainsKey(userId);

    public DesktopSession GetSession(string userId)
 => TryGetSession(userId) ?? throw new InvalidOperationException("暂未登录 " + userId);

    public DesktopSession? TryGetSession(string userId)
 => Mass.Application.Netease.Netease.Sessions.GetValueOrDefault(userId) as DesktopSession;

    public async Task InitAsync()
    {
        using var client = new HttpClient();
        var dictionary = JsonSerializer.Deserialize<Dictionary<string, EntityJavaPatch>>("{" + (await client.GetStringAsync(DesktopUrlStore.JavaPatchUrl)).TrimEnd(',', '\n') + "}");
        string[] source = [.. (dictionary ?? throw new ApplicationException("未能获取版本列表")).Keys];
        NeteaseVersion = source.Last();
        NeteasePatchList = dictionary;
        Client.AddDefaultHeader(DesktopHeaderStore.UserAgent, DesktopHeaderStore.DefaultUserAgentPrefix + NeteaseVersion);
        AuthServers = (await client.GetFromJsonAsync<EntityAuthServer[]>(DesktopUrlStore.AuthServerUrl)) ?? throw new ApplicationException("未能获取验证服务器列表");
        TransferServers = (await client.GetFromJsonAsync<EntityTransferServer[]>(DesktopUrlStore.TransferServerUrl)) ?? throw new ApplicationException("未能获取中转服务器列表");
    }

    public async Task<DesktopSession> LoginAsync(string cookies)
    {
        EntityLoginOtpDto? entityLoginOtpDto;
        try
        {
            entityLoginOtpDto = JsonSerializer.Deserialize<EntityLoginOtpDto>(cookies);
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

    private async Task<DesktopSession> LoginAsync(EntityLoginOtpDto dto)
    {
        EntitySAuth sAuth = dto.Json;
        EntityMgbSdk mgbSdk = await NeteaseMgbSdk.Desktop.AuthSessionAsync(sAuth);
        if (Mass.Application.Netease.Netease.AccountIdDic.TryGetValue(mgbSdk.Aid, out var value) && TryGetSession(value) is DesktopSession existing)
        {
            return existing;
        }
        EntityLoginOtp entityLoginOtp = await LoginOtpAsync(dto);
        EntityAuthenticationOtp entityAuthenticationOtp = await AuthenticationOtpAsync(new EntityAuthenticationOtpDto
        {
            SaData = new EntityAuthenticationOtpDetail
            {
                Udid = sAuth.UniqueDeviceId,
                AppVersion = NeteaseVersion,
                PayChannel = sAuth.AppChannel
            },
            AuthJson = dto.Json,
            Version = new EntityAuthenticationOtpVersion
            {
                Version = NeteaseVersion
            },
            Aid = entityLoginOtp.Aid.ToString(),
            OtpToken = entityLoginOtp.OtpToken,
            LockTime = 0L
        });
        Mass.Application.Netease.Netease.AccountIdDic[mgbSdk.Aid] = entityAuthenticationOtp.EntityId;
        DesktopSession session = TryGetSession(entityAuthenticationOtp.EntityId) ?? new DesktopSession(entityAuthenticationOtp.EntityId, entityAuthenticationOtp.Token);
        session.Token = entityAuthenticationOtp.Token;
        Mass.Application.Netease.Netease.Sessions[entityAuthenticationOtp.EntityId] = session;
        await session.InterLoginStartAsync();
        return session;
    }

    private async Task<EntityLoginOtp> LoginOtpAsync(EntityLoginOtpDto dto)
    {
        EntityLoginOtp entityLoginOtp = (await Client.ExecuteAsync<Entity<EntityLoginOtp>>(new RestRequest(DesktopUrlStore.CoreServerUrl + "/login-otp", Method.Post).AddJsonBody(dto))).EnsureSuccessStatusCode("未能通过 LoginOtp 认证");
        Logger.Debug("Successfully authenticated via LoginOtp. Aid: {Aid}, Token: {Token}.", entityLoginOtp.Aid, entityLoginOtp.OtpToken);
        return entityLoginOtp;
    }

    private async Task<EntityAuthenticationOtp> AuthenticationOtpAsync(EntityAuthenticationOtpDto dto)
    {
        EntityAuthenticationOtp entityAuthenticationOtp = (await Client.ExecuteDesktopAsync<Entity<EntityAuthenticationOtp>>(new RestRequest(DesktopUrlStore.CoreServerUrl + "/authentication-otp", Method.Post).AddDesktopEncryptParameter(dto))).EnsureSuccessStatusCode("未能通过 AuthenticationOtp 认证");
        Logger.Debug("Successfully authenticated via AuthenticationOtp. UserId: {UserId}, Token: {Token}.", Convert.ToInt64(entityAuthenticationOtp.EntityId), entityAuthenticationOtp.Token);
        return entityAuthenticationOtp;
    }

    internal async Task<EntityAuthenticationOtp> AuthenticationUpdateAsync(string userId, string userToken)
    {
        var body = JsonHelper.Serialize(new EntityAuthenticationUpdate
        {
            EntityId = Convert.ToUInt64(userId)
        });
        EntityAuthenticationOtp entityAuthenticationOtp = (await Client.ExecuteDesktopAsync<Entity<EntityAuthenticationOtp>>(new RestRequest(DesktopUrlStore.CoreServerUrl + "/authentication/update", Method.Post).AddDesktopEncryptParameter(body).AddNeteaseHeaders(userId, userToken, body))).EnsureSuccessStatusCode("未能通过 AuthenticationUpdate 认证");
        Logger.Debug("Successfully executed AuthenticationUpdate. UserId: {UserId} Token: {Token}.", Convert.ToInt64(entityAuthenticationOtp.EntityId), entityAuthenticationOtp.Token);
        return entityAuthenticationOtp;
    }

    public async Task<EntityLanGameRoom[]> GetRelatedLanGameRooms(int count = 50)
    {
        return [.. (await Client.ExecuteAsync<EntityRelatedLanGameRoomResponse>(new RestRequest(DesktopUrlStore.TransferServerHttpUrl + "/room-related", Method.Post).AddStringBody(JsonHelper.Serialize(new EntityGetRelatedLanGameRoomsDto
        {
            Count = count
        }), DataFormat.None))).EnsureSuccessStatusCode("未能获取房间列表").List.Select((EntityLanGameRoomInfo r) => new EntityLanGameRoom(r))];
    }

    public async Task<EntityLanGameRoom> GetSingleLanGameRoom(uint hostId, uint roomId)
    {
        return new EntityLanGameRoom((await Client.ExecuteAsync<EntitySingleLanGameRoomResponse>(new RestRequest(DesktopUrlStore.TransferServerHttpUrl + "/single-room-info", Method.Post).AddStringBody(JsonHelper.Serialize(new EntityGetSingleLanGameRoomDto
        {
            HostId = hostId,
            RoomId = roomId
        }), DataFormat.None))).EnsureSuccessStatusCode("未能获取房间列表").Info ?? throw new InvalidOperationException("房间信息为空"))
        {
            RoomId = roomId,
            HostId = hostId
        };
    }

    public async Task<EntityLanGameRoom[]> SearchLanGameRoom(string name)
    {
        return [.. (await Client.ExecuteAsync<EntityRelatedLanGameRoomResponse>(new RestRequest(DesktopUrlStore.TransferServerHttpUrl + "/room-with-name", Method.Post).AddStringBody(JsonHelper.Serialize(new EntitySearchLanGameRoomDto
        {
            Name = name
        }), DataFormat.None))).EnsureSuccessStatusCode("未能获取房间列表").List.Select((EntityLanGameRoomInfo r) => new EntityLanGameRoom(r))];
    }

    public void Dispose()
    {
        Client.Dispose();
        GC.SuppressFinalize(this);
    }

    public static async Task<string> DownloadPlayerSkinAsync(string directoryPath, string itemId, string url)
    {
        var imageName = "skin_" + itemId + ".png";
        var imagePath = Path.Combine(directoryPath, imageName);
        var skinDirectory = Path.Combine(directoryPath, itemId);
        var skinImageName = Path.Combine(itemId, imageName);
        var skinImagePath = Path.Combine(directoryPath, skinImageName);
        await PlayerSkinDownloadLock.WaitAsync();
        try
        {
            if (!File.Exists(skinImagePath) || !File.Exists(Path.ChangeExtension(skinImagePath, ".json")))
            {
                if (!new Uri(url).AbsolutePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && File.Exists(imagePath))
                {
                    return imageName;
                }
                Logger.Debug("Downloading player skin from '{Url}' to '{ImagePath}'", url, imagePath);
                var data = await Instance.Client.DownloadDataAsync(new RestRequest(url));
                if (data != null)
                {
                    byte[]? array = null;
                    if (!IsSkinPng(data))
                    {
                        using var stream = new MemoryStream(data);
                        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                        ZipArchiveEntry entry = archive.Entries.Where((ZipArchiveEntry zipArchiveEntry) => zipArchiveEntry.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).OrderBy((ZipArchiveEntry zipArchiveEntry) => zipArchiveEntry.FullName, StringComparer.Ordinal).FirstOrDefault() ?? throw new InvalidDataException("Player skin archive contains no PNG.");
                        ZipArchiveEntry geometryEntry = archive.Entries.FirstOrDefault((ZipArchiveEntry zipArchiveEntry) => zipArchiveEntry.Name.Equals("geometry.json", StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidDataException("Player skin archive contains no geometry.json.");
                        data = await ReadSkinEntryAsync(entry);
                        array = await ReadSkinEntryAsync(geometryEntry);
                        if (!IsSkinPng(data))
                        {
                            throw new InvalidDataException("Player skin is not a PNG.");
                        }
                        Directory.CreateDirectory(skinDirectory);
                        archive.ExtractToDirectory(skinDirectory, overwriteFiles: true);
                        imageName = skinImageName;
                        imagePath = skinImagePath;
                    }
                    if (!IsSkinPng(data))
                    {
                        throw new InvalidDataException("Player skin is not a PNG.");
                    }
                    Directory.CreateDirectory(directoryPath);
                    if (array != null)
                    {
                        await File.WriteAllBytesAsync(Path.ChangeExtension(imagePath, ".json"), array);
                    }
                    var temporaryPath = imagePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        await File.WriteAllBytesAsync(temporaryPath, data);
                        File.Move(temporaryPath, imagePath, overwrite: true);
                    }
                    finally
                    {
                        if (File.Exists(temporaryPath))
                        {
                            File.Delete(temporaryPath);
                        }
                    }
                    return imageName;
                }
                return string.Empty;
            }
            return skinImageName;
        }
        finally
        {
            PlayerSkinDownloadLock.Release();
        }
    }

    private static bool IsSkinPng(byte[]? data)
        => data.AsSpan().StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]);

    private static async Task<byte[]> ReadSkinEntryAsync(ZipArchiveEntry entry)
    {
        if (entry.Length > 16777216)
        {
            throw new InvalidDataException("Player skin archive entry exceeds 16 MiB.");
        }
        using var source = entry.Open();
        using var target = new MemoryStream();
        await source.CopyToAsync(target);
        return target.ToArray();
    }
}
