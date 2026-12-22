using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Mass.Application.Exceptions;
using Mass.Application.Extensions;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities;
using Mass.Domain.Desktop.Entities.MPay;
using Mass.Domain.Desktop.Entities.SAuth;
using RestSharp;

namespace Mass.Application.Desktop.MPay;

public class MPay(string gameId, string gameVersion) : IDisposable
{
    private readonly RestClient _client = new("https://service.mkey.163.com");

    private readonly string _deviceName = "PC-" + RandomHelper.GetString(12);

    private readonly string _macAddress = RandomHelper.GetMacAddress();

    private readonly string _uniqueId = ConfigHelper.GetString("data/" + gameId + "-id.dat", Guid.NewGuid().ToString());

    public static MPay X19 { get; } = new MPay("aecfrxodyqaaaajp-g-x19", NeteaseDesktop.Instance.NeteaseVersion);

    private async Task<EntityMPayDevice> GetDevicesAsync()
    {
        var devicePath = "data/" + gameId + "-device.dat";
        var entityMPayDevice = ConfigHelper.Get<EntityMPayDevice>(devicePath);
        if (entityMPayDevice == null)
        {
            EntityMPayDevices entityMPayDevices = (await _client.ExecuteAsync<EntityMPayDevices>(BuildRequest("/mpay/games/aecfrxodyqaaaajp-g-x19/devices").AddParameter("mcount_transaction_id", "0").AddParameter("app_channel", "netease").AddParameter("brand", "Microsoft")
                .AddParameter("device_model", "pc_mode")
                .AddParameter("device_name", _deviceName)
                .AddParameter("device_type", "Computer")
                .AddParameter("init_urs_device", "0")
                .AddParameter("mac", _macAddress)
                .AddParameter("resolution", "1920*1080")
                .AddParameter("system_name", "windows")
                .AddParameter("system_version", "10.0.22621")
                .AddParameter("unique_id", _uniqueId))).EnsureSuccessStatusCode("未能获取 MPay Devices", checkCode: false);
            EnsureSuccessStatusCode(entityMPayDevices);
            entityMPayDevice = entityMPayDevices.Device;
            ConfigHelper.Set(devicePath, entityMPayDevice);
        }
        return entityMPayDevice;
    }

    public async Task<string> DevicesUserAsync(string username, string password)
    {
        EntityMPayDevice device = await GetDevicesAsync();
        EntityMPayDevicesUser data = (await _client.ExecuteAsync<EntityMPayDevicesUser>(BuildRequest("/mpay/games/aecfrxodyqaaaajp-g-x19/devices/" + device.Id + "/users").AddParameter("mcount_transaction_id", "0").AddParameter("app_channel", "netease").AddParameter("un", username.ToBase64())
            .AddParameter("params", EncryptDeviceUserParams(device, username, password)))).EnsureSuccessStatusCode("未能登录网易账号", checkCode: false);
        return ToCookies(device, data);
    }

    private string EncryptDeviceUserParams(EntityMPayDevice device, string username, string password)
    {
        using var aes = Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;
        aes.BlockSize = 128;
        aes.KeySize = 128;
        aes.Key = device.Key.HexToBytes();
        using ICryptoTransform cryptoTransform = aes.CreateEncryptor();
        var passwordHash = password.Md5Hex(upperCase: false);
        var bytes = Encoding.ASCII.GetBytes(JsonHelper.Serialize(new EntityMPayDevicesUserDto
        {
            Password = passwordHash,
            Username = username,
            UniqueId = _uniqueId
        }));
        return cryptoTransform.TransformFinalBlock(bytes, 0, bytes.Length).ToHex();
    }

    public async Task<string> MobileVerifyPasswordAsync(string mobile, string password)
    {
        EntityMPayDevice device = await GetDevicesAsync();
        EntityMPayDevicesUser data = (await _client.ExecuteAsync<EntityMPayDevicesUser>(BuildRequest("/mpay/api/users/login/mobile/verify_pwd").AddQueryParameter("un", mobile.ToBase64()).AddParameter("app_channel", "netease.allysdk3rd").AddParameter("device_id", device.Id)
            .AddParameter("login_for", "1")
            .AddParameter("mcount_transaction_id", "3")
            .AddParameter("mobile", mobile)
            .AddParameter("opt_fields", "nickname,avatar,realname_status,mobile_bind_status,mask_related_mobile,related_login_status")
            .AddParameter("password", password.Md5Hex(upperCase: false)))).EnsureSuccessStatusCode("未能登录网易账号", checkCode: false);
        return ToCookies(device, data);
    }

    public async Task<string> MobileVerifyCodeAsync(string mobile, string code)
    {
        EntityMPayDevice device = await GetDevicesAsync();
        EntityMPayTicket entityMPayTicket = (await _client.ExecuteAsync<EntityMPayTicket>(BuildRequest("/mpay/api/users/login/mobile/verify_sms").AddParameter("app_channel", "netease.allysdk3rd").AddParameter("device_id", device.Id).AddParameter("login_for", "1")
            .AddParameter("mcount_transaction_id", "3")
            .AddParameter("mobile", mobile)
            .AddParameter("smscode", code)
            .AddParameter("up_content", ""))).EnsureSuccessStatusCode("未能登录网易账号", checkCode: false);
        EnsureSuccessStatusCode(entityMPayTicket);
        EntityMPayDevicesUser data = (await _client.ExecuteAsync<EntityMPayDevicesUser>(BuildRequest("/mpay/api/users/login/mobile/finish").AddQueryParameter("un", mobile.ToBase64()).AddParameter("app_channel", "netease.allysdk3rd").AddParameter("device_id", device.Id)
            .AddParameter("login_for", "1")
            .AddParameter("mcount_transaction_id", "3")
            .AddParameter("ticket", entityMPayTicket.Ticket)
            .AddParameter("up_content", "c1.0.0"))).EnsureSuccessStatusCode("未能登录网易账号", checkCode: false);
        return ToCookies(device, data);
    }

    public async Task SendMobileSmsCodeAsync(string mobile)
    {
        EntityMPayDevice entityMPayDevice = await GetDevicesAsync();
        EnsureSuccessStatusCode((await _client.ExecuteAsync<EntityMPayResponse>(BuildRequest("/mpay/api/users/login/mobile/get_sms").AddParameter("app_channel", "netease.allysdk3rd").AddParameter("device_id", entityMPayDevice.Id).AddParameter("login_for", "1")
            .AddParameter("mcount_transaction_id", "3")
            .AddParameter("mobile", mobile))).EnsureSuccessStatusCode("未能发送验证码", checkCode: false));
    }

    private static string ToCookies(EntityMPayDevice device, EntityMPayDevicesUser data)
    {
        EnsureSuccessStatusCode(data);
        if (data.User.RealNameStatus != 0)
        {
            if (data.User.RealNameVerifyStatus == 3)
            {
                throw new HttpRequestException("未能登录网易账号，实名未通过验证");
            }
            return JsonHelper.Serialize(new EntityLoginOtpDto
            {
                Json = new EntitySAuth
                {
                    SdkUserId = data.User.Id,
                    SessionId = data.User.Token,
                    DeviceId = device.Id,
                    UniqueDeviceId = Guid.NewGuid().ToString("N").ToLowerInvariant()
                }
            });
        }
        throw new HttpRequestException("未能登录网易账号，未实名");
    }

    private RestRequest BuildRequest(string resource)
    {
        return new RestRequest(resource, Method.Post).AddParameter("app_mode", "2").AddParameter("app_type", "games").AddParameter("arch", "win_x64")
            .AddParameter("cv", "c4.17.2")
            .AddParameter("mcount_app_key", "EEkEEXLymcNjM42yLY3Bn6AO15aGy4yq")
            .AddParameter("process_id", Environment.ProcessId)
            .AddParameter("sv", "10.0.22621")
            .AddParameter("updater_cv", "c1.0.0")
            .AddParameter("game_id", gameId)
            .AddParameter("gv", gameVersion);
    }

    private static void EnsureSuccessStatusCode(EntityMPayResponse data)
    {
        if (data.Code != 0)
        {
            throw new NeedVerifyException(data.Reason, data.VerifyUrl);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        GC.SuppressFinalize(this);
    }
}
