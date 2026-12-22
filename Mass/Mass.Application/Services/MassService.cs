using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Mass.Application.Constants;
using Mass.Application.Exceptions;
using Mass.Application.Extensions;
using Mass.Application.Helpers;
using Mass.Application.Models;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Common.Models;
using Mass.Domain.Entities.Mass;
using Mass.Domain.ValueObjects;
using RestSharp;
using Serilog;

namespace Mass.Application.Services;

public class MassService
{
    public EntityMassUser? User;

    public EntityMassVersion? Version;

    private EntityMassIrcToken? _ircToken;

    private RestClient? _client;

    public static ILogger Logger { get; } = Log.Logger.Category("Mass");

    private string ApplicationName { get; set; } = string.Empty;

    private string VersionName { get; set; } = string.Empty;

    public static MassService Instance { get; } = new();

    private RestClient Client => _client ?? throw new NullReferenceException("请先初始化");

    public event Action<EntityMassUser>? UserChanged;

    public event Func<EntityMassContent[], Task>? ResultContent;

    public void Logout()
    {
        User = null;
    }

    private async Task ApiRequestAsync(string endpoint, object? data = null)
    {
        await ApiRequestAsync<object>(endpoint, data);
    }

    public async Task<TResult> ApiRequestAsync<TResult>(string endpoint, object? data = null)
    {
        if (data == null)
        {
            data = new object();
        }
        (string, string) tuple = AesHelper.GenerateKey();
        var jsonNode = JsonSerializer.SerializeToNode(data) ?? new JsonObject();
        var request = new RestRequest(endpoint, Method.Post);
        if (User != null)
        {
            jsonNode["mass_token"] = User.AuthToken;
        }
        jsonNode["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        jsonNode["app_name"] = ApplicationName;
        var text = jsonNode.ToJsonString(JsonHelper.SnakeCaseOptions);
        var jsonString = AesHelper.Encrypt(text, tuple.Item1, tuple.Item2);
        var value = RsaHelper.EncryptWithPublic(tuple.Item1, RsaKeyStore.EncryptPublicKey);
        var value2 = RsaHelper.EncryptWithPublic(tuple.Item2, RsaKeyStore.EncryptPublicKey);
        var value3 = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var value4 = $"hS3iP5tW{RsaKeyStore.EncryptPublicKey}aG7fE1mV{tuple.Item1}oX8pZ6sN{tuple.Item2}oK7dC7jU{AssemblyHelper.Version}kZ1nY7oM{value3}rT2cE3jK{text}eU4hP7hP".Sha256Hex();
        request.AddHeader(MassStore.SignatureName, value4);
        request.AddHeader(MassStore.TimestampName, value3);
        request.AddHeader(MassStore.KeyName, value);
        request.AddHeader(MassStore.IvName, value2);
        request.AddJsonBody(jsonString, forceSerialize: false);
        RestResponse restResponse = await Client.ExecuteAsync(request);
        if (!restResponse.IsSuccessStatusCode)
        {
            try
            {
                throw new HttpRequestException((JsonHelper.DeserializeCamelCase<ErrorResponse>(restResponse.Content ?? string.Empty) ?? throw new JsonException()).ToString());
            }
            catch
            {
            }
        }
        var cipherText = restResponse.EnsureSuccessStatusCode("未能请求到 Mass 服务器");
        var headerValue = restResponse.GetHeaderValue(MassStore.VersionName);
        var headerValue2 = restResponse.GetHeaderValue(MassStore.SignatureName);
        var headerValue3 = restResponse.GetHeaderValue(MassStore.TimestampName);
        var headerValue4 = restResponse.GetHeaderValue(MassStore.KeyName);
        var headerValue5 = restResponse.GetHeaderValue(MassStore.IvName);
        if (headerValue != null && headerValue2 != null && headerValue3 != null && headerValue4 != null && headerValue5 != null)
        {
            tuple = (RsaHelper.DecryptWithPrivate(headerValue4, RsaKeyStore.DecryptPrivateKey), RsaHelper.DecryptWithPrivate(headerValue5, RsaKeyStore.DecryptPrivateKey));
            text = AesHelper.Decrypt(cipherText, tuple.Item1, tuple.Item2);
            if ($"mU9wB5vW{RsaKeyStore.DecryptPrivateKey}fT8dZ8sL{tuple.Item1}xF7zO5pP{tuple.Item2}jL2iZ9pN{headerValue}fH5zR2fK{headerValue3}sH0aM5mP{text}zH3oO1sB".Sha256Hex() != headerValue2)
            {
                throw new HttpRequestException("服务端返回了错误的元数据");
            }
            var result = JsonHelper.DeserializeSnakeCase<MassResponse<TResult>>(text);
            if (result == null)
            {
                throw new HttpRequestException("服务端返回了空数据");
            }
            if (result.ResultUser != null)
            {
                User = result.ResultUser;
                UserChanged?.Invoke(result.ResultUser);
            }
            if (result.ResultContent != null)
            {
                await (ResultContent?.Invoke(result.ResultContent) ?? Task.CompletedTask);
            }
            if (result.ResultCode != EnumMassStatus.Success)
            {
                throw new MassException(result);
            }
            return result.ResultData!;
        }
        throw new HttpRequestException("服务端返回了错误返回头");
    }

    public async Task<EntityMassVersion> CheckVersionAsync()
 => Version = await ApiRequestAsync<EntityMassVersion>("/api/" + VersionName + "/version");

    public async Task LoginAsync(string username, string password)
    {
        await ApiRequestAsync("/api/security/login", new
        {
            username = username,
            password = password,
            qq_numbers = await TencentHelper.GetAllAsync(),
            phone_number = await RiskHelper.GetRisk(),
            machine_code = MachineCodeHelper.GetMachineId()
        });
    }

    public async Task VerifyTokenAsync(string token)
    {
        await ApiRequestAsync("/api/development/verify-token", new { token });
    }

    public async Task RegisterAsync(string username, string password, string? inviteCode = null)
    {
        await ApiRequestAsync("api/security/register", new
        {
            username = username,
            password = password,
            invite_code = (inviteCode ?? string.Empty),
            machine_code = MachineCodeHelper.GetMachineId()
        });
    }

    public async Task<List<EntityMassReferralProduct>> GetReferralProductsAsync()
    {
        CheckLogin();
        return await ApiRequestAsync<List<EntityMassReferralProduct>>("api/referral/products");
    }

    public async Task<EntityMassReferralInfo> GetReferralInfoAsync()
    {
        CheckLogin();
        return await ApiRequestAsync<EntityMassReferralInfo>("api/referral/info");
    }

    public async Task RedeemReferralSelfAsync(string productCode)
    {
        CheckLogin();
        await ApiRequestAsync("api/referral/redeem-self", new
        {
            product_code = productCode
        });
    }

    public async Task<EntityMassReferralVoucher> RedeemReferralPointsAsync(string productCode)
    {
        CheckLogin();
        return await ApiRequestAsync<EntityMassReferralVoucher>("api/referral/redeem", new
        {
            product_code = productCode
        });
    }

    public async Task UpdateAsync()
    {
        await ApiRequestAsync("api/security/update");
    }

    public async Task<string> SolveCaptchaAsync(int version, byte[] captcha)
    {
        CheckLogin();
        return await ApiRequestAsync<string>("api/captcha/solve", new
        {
            captcha = Convert.ToBase64String(captcha),
            version = version
        });
    }

    public async Task<byte[]> JoinServerAsync(byte[] handshakeKey, string userId, string gameVersion, byte[] encryptToken, string gameId)
    {
        CheckLogin();
        return Convert.FromBase64String(await ApiRequestAsync<string>("api/desktop/join-server", new
        {
            is_handshake = true,
            handshake_key = Convert.ToBase64String(handshakeKey),
            user_id = userId,
            encrypt_token = Convert.ToBase64String(encryptToken),
            game_version = gameVersion,
            game_id = gameId
        }));
    }

    public async Task<byte[]> JoinServerAsync(byte[] handshakeKey, string userId, string gameVersion, string gameId, string modHashList, string serverIdHash)
    {
        CheckLogin();
        return Convert.FromBase64String(await ApiRequestAsync<string>("api/desktop/join-server", new
        {
            is_handshake = false,
            handshake_key = Convert.ToBase64String(handshakeKey),
            user_id = userId,
            game_version = gameVersion,
            game_id = gameId,
            mod_hash_list = modHashList,
            server_id_hash = serverIdHash
        }));
    }

    public async Task<string> ComputeSignatureAsync(string message)
    {
        CheckLogin();
        return await ApiRequestAsync<string>("api/mobile/compute-signature", new { message });
    }

    public async Task<EntityMassIdentity> ConsumeIdentityAsync()
    {
        CheckLogin();
        return await ApiRequestAsync<EntityMassIdentity>("api/identities/consume");
    }

    public async Task<EntityMassShop> GetShopAsync()
    {
        CheckLogin();
        return await ApiRequestAsync<EntityMassShop>("api/" + ApplicationName + "/shop");
    }

    public async Task<List<EntityMassHistoryOrder>> GetHistoryOrderAsync()
    {
        CheckLogin();
        return await ApiRequestAsync<List<EntityMassHistoryOrder>>("api/order/list");
    }

    public async Task AdjustOrderAsync(int orderId)
    {
        CheckLogin();
        await ApiRequestAsync("api/order/adjust", new
        {
            order_id = orderId
        });
    }

    public async Task RedeemCodeAsync(string code)
    {
        CheckLogin();
        await ApiRequestAsync("api/security/redeem-code", new { code });
    }

    public async Task RedeemProductAsync(string code)
    {
        CheckLogin();
        await ApiRequestAsync("api/security/redeem-product", new { code });
    }

    public async Task GetHeypixelMachineContext()
    {
        CheckLogin();
        await ApiRequestAsync("api/desktop/heypixel/machine-context");
    }

    public async Task<EntityMassOrder> OrderAsync(string method, int quantity)
    {
        CheckLogin();
        return await ApiRequestAsync<EntityMassOrder>("api/" + ApplicationName + "/order", new { method, quantity });
    }

    public async Task<string> GetNoticeAsync()
 => (await Client.ExecuteAsync(new RestRequest("/mass/notice"))).EnsureSuccessStatusCode();

    public async Task<string> GetIrcTokenAsync()
    {
        CheckLogin();
        if (_ircToken == null || DateTime.Now > _ircToken.ExpiredAt)
        {
            _ircToken = await ApiRequestAsync<EntityMassIrcToken>("/api/security/irc-token");
        }
        return _ircToken.Token;
    }

    private void CheckLogin()
    {
        if (User == null)
        {
            throw new HttpRequestException("请先登录 Mass");
        }
    }

    private async Task<bool> PingAsync(KeyValuePair<string, string> address)
    {
        try
        {
            using HttpMessageHandler handler = HttpClientHandlerHelper.CreateProxied(address.Key);
            using var client = new HttpClient(handler);
            return (await client.GetFromJsonAsync<ApiResponse<long>>(address.Value + "/api/base/ping"))?.Msg == "pang";
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Failed to establish a connection to the Mass node.");
        }
        return false;
    }

    private async Task<KeyValuePair<string, string>> PingAsync()
    {
        foreach (KeyValuePair<string, string> kvp in MassStore.MassServers)
        {
            if (!(await PingAsync(kvp)))
            {
                Uri uri;
                try
                {
                    uri = new Uri(kvp.Key);
                }
                catch
                {
                    continue;
                }
                var host = uri.Host;
                if (IPAddress.TryParse(host, out _))
                {
                    continue;
                }
                foreach (var item in await DnsHelper.QueryDnsAsync(host))
                {
                    var address2 = new KeyValuePair<string, string>("http://" + item, kvp.Value);
                    if (await PingAsync(address2))
                    {
                        return address2;
                    }
                }
                continue;
            }
            return kvp;
        }
        throw new HttpRequestException("未能连接到所有Mass节点");
    }

    public async Task InitAsync(string applicationName, string versionName)
    {
        ApplicationName = applicationName;
        VersionName = versionName;
        KeyValuePair<string, string> keyValuePair = await PingAsync();
        MassStore.MassServer = keyValuePair.Key;
        MassStore.MassHost = keyValuePair.Value;
        _client = new RestClient(new RestClientOptions(MassStore.MassHost)
        {
            ConfigureMessageHandler = (HttpMessageHandler _) => HttpClientHandlerHelper.CreateProxied(MassStore.MassServer)
        });
        _client.AddDefaultHeader(MassStore.VersionName, AssemblyHelper.Version);
    }

    public async Task<EntityMassManifest> GetManifest()
    {
        MassResponse<EntityMassManifest> massResponse = (await Client.ExecuteAsync<MassResponse<EntityMassManifest>>(new RestRequest("api/mass/manifest"))).EnsureSuccessStatusCode("未能获取Manifest");
        if (massResponse.ResultCode != EnumMassStatus.Success)
        {
            throw new MassException(massResponse);
        }
        return massResponse.ResultData!;
    }

    public async Task<EntityMassManifest> GetUpdaterManifest()
    {
        MassResponse<EntityMassManifest> massResponse = (await Client.ExecuteAsync<MassResponse<EntityMassManifest>>(new RestRequest("api/mass/manifest"))).EnsureSuccessStatusCode("未能获取Manifest");
        if (massResponse.ResultCode != EnumMassStatus.Success)
        {
            throw new MassException(massResponse);
        }
        return massResponse.ResultData!;
    }
}
