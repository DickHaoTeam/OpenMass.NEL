using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Pc4399;
using Mass.Application.Mobile;
using Mass.Application.Mobile.Com4399;
using Mass.Common.Helpers;
using Mass.WinUI.Enums;

namespace Mass.WinUI.Models;

public class NeteaseAccount
{
    [JsonPropertyName("platform")] public EnumAccountPlatform Platform { get; init; }

    [JsonPropertyName("type")] public EnumAccountType Type { get; init; }

    [JsonPropertyName("id")] public string UserId { get; init; } = string.Empty;

    [JsonPropertyName("account")] public string Account { get; init; } = string.Empty;

    [JsonPropertyName("pwd")] public string Password { get; init; } = string.Empty;

    [JsonPropertyName("cookie")] public string Cookies { get; init; } = string.Empty;

    [JsonPropertyName("note")] public string Notes { get; set; } = string.Empty;

    [JsonPropertyName("create_at")] public DateTime CreateAt { get; init; } = DateTime.Now;

    [JsonPropertyName("login_at")] public DateTime LoginAt { get; set; } = DateTime.Now;

    [JsonIgnore] public DesktopSession? Session { get; set; }

    public override bool Equals(object? obj)
    {
        if (obj is not NeteaseAccount neteaseAccount) return false;
        if (neteaseAccount.Platform != Platform) return false;
        if (string.IsNullOrEmpty(neteaseAccount.Cookies) || string.IsNullOrEmpty(Cookies) ||
            !(neteaseAccount.Cookies == Cookies))
        {
            var type = Type;
            var type2 = neteaseAccount.Type;
            if (((uint)(type - 5) <= 1u && (uint)(type2 - 5) <= 1u) || Type == neteaseAccount.Type)
                return neteaseAccount.UserId == UserId;
            return false;
        }

        return true;
    }

    public override int GetHashCode()
    {
        var platform = Platform;
        var value = Type != EnumAccountType.RandomCom4399 ? Type : EnumAccountType.Com4399;
        return HashCode.Combine(platform, value, UserId);
    }

    public static NeteaseAccount CreateCom4399(EnumAccountPlatform platform, string userId, string username,
        string password, bool isRandom = false)
    {
        return new NeteaseAccount
        {
            Platform = platform,
            Type = isRandom ? EnumAccountType.RandomCom4399 : EnumAccountType.Com4399,
            Account = username,
            Password = password,
            UserId = userId
        };
    }

    public static NeteaseAccount CreatePc4399(string userId, string username, string password)
    {
        return new NeteaseAccount
        {
            Platform = EnumAccountPlatform.Desktop,
            Type = EnumAccountType.Pc4399,
            Account = username,
            Password = password,
            UserId = userId
        };
    }

    public static NeteaseAccount Create163(EnumAccountPlatform platform, string userId, string username,
        string password, string cookies)
    {
        return new NeteaseAccount
        {
            Platform = platform,
            Type = EnumAccountType.Email163,
            Account = username,
            Password = password,
            Cookies = cookies,
            UserId = userId
        };
    }

    public static NeteaseAccount CreateCookies(EnumAccountPlatform platform, string userId, string cookies)
    {
        return new NeteaseAccount
        {
            Platform = platform,
            Type = EnumAccountType.Cookies,
            Cookies = cookies,
            UserId = userId
        };
    }

    public static NeteaseAccount CreateMobileSms(EnumAccountPlatform platform, string userId, string mobile,
        string cookies)
    {
        return new NeteaseAccount
        {
            Platform = platform,
            Type = EnumAccountType.MobileSms,
            Account = mobile,
            Cookies = cookies,
            UserId = userId
        };
    }

    public static NeteaseAccount CreateMobilePwd(EnumAccountPlatform platform, string userId, string mobile,
        string password, string cookies)
    {
        return new NeteaseAccount
        {
            Platform = platform,
            Type = EnumAccountType.MobilePwd,
            Account = mobile,
            Password = password,
            Cookies = cookies,
            UserId = userId
        };
    }

    public async Task<DesktopSession> LoginAsync()
    {
        if (Session == null)
        {
            var type = Type;
            string text;
            if (type == EnumAccountType.Pc4399)
                text = await Pc4399.LoginAsync(Account, Password);
            else
                text = (uint)(type - 5) <= 1u ? await Com4399.Instance.LoginAsync(Account, Password) : Cookies;
            var cookies = text;
            var desktopSession = Platform != EnumAccountPlatform.Desktop
                ? await NeteaseMobile.Instance.LoginAsync(cookies)
                : await NeteaseDesktop.Instance.LoginAsync(cookies);
            return Session = desktopSession;
        }

        return Session;
    }

    public static NeteaseAccount? Import(string line)
    {
        if (line.Trim().StartsWith('#')) return null;
        if (string.IsNullOrWhiteSpace(line)) return null;
        var parts = SplitEscaped(line);
        parts = [.. parts.Select(p => p.Replace("\\|", "|"))];
        if (parts.Length >= 6)
        {
            var text = parts[0];
            EnumAccountPlatform? enumAccountPlatform;
            if (text == "desktop")
                enumAccountPlatform = EnumAccountPlatform.Desktop;
            else
                enumAccountPlatform = text == "mobile" ? new EnumAccountPlatform?(EnumAccountPlatform.Mobile) : null;
            var enumAccountPlatform2 = enumAccountPlatform;
            if (!enumAccountPlatform2.HasValue)
            {
                App.Logger.Warning("Cannot import '{Line}': unknown platform '{Type}'", line, parts[0]);
                return null;
            }

            var propertyValue = parts[1] switch
            {
                "phone_sms" => (EnumAccountType?)EnumAccountType.MobileSms,
                "phone_pwd" => EnumAccountType.MobilePwd,
                "163" => EnumAccountType.Email163,
                "4399com" => EnumAccountType.Com4399,
                "4399pc" => EnumAccountType.Pc4399,
                "cookies" => EnumAccountType.Cookies,
                _ => null
            };
            if (propertyValue.HasValue)
            {
                var text2 = parts[2];
                var account = parts[3];
                var password = parts[4];
                var cookies = parts[5];
                var notes = Get(6);
                var createAt = GetDateTime(7);
                var loginAt = GetDateTime(8);
                var result = new NeteaseAccount
                {
                    Platform = enumAccountPlatform2.Value,
                    Type = propertyValue.Value,
                    UserId = text2,
                    Account = account,
                    Password = password,
                    Cookies = cookies,
                    Notes = notes,
                    CreateAt = createAt,
                    LoginAt = loginAt
                };
                App.Logger.Debug("Imported account '{Account}' as {Type}", text2, propertyValue);
                return result;
            }

            App.Logger.Warning("Cannot import '{Line}': unknown type '{Type}'", line, parts[1]);
            return null;
        }

        App.Logger.Warning("Cannot import '{Line}': parts count {Count} is less than 6", line, parts.Length);
        return null;

        string Get(int index)
        {
            if (index >= parts.Length) return string.Empty;
            return parts[index];
        }

        DateTime GetDateTime(int index)
        {
            if (!DateTime.TryParseExact(Get(index), "O", null, DateTimeStyles.RoundtripKind, out var result2))
                return DateTime.Now;
            return result2;
        }

        static string[] SplitEscaped(string obj)
        {
            List<string> list = [];
            StringBuilder stringBuilder = new();
            for (var i = 0; i < obj.Length; i++)
            {
                var c = obj[i];
                if (c != '\\')
                {
                    if (c == '|')
                    {
                        list.Add(stringBuilder.ToString());
                        stringBuilder.Clear();
                        continue;
                    }
                }
                else if (i + 1 < obj.Length && obj[i + 1] == '|')
                {
                    stringBuilder.Append('|');
                    i++;
                    continue;
                }

                stringBuilder.Append(obj[i]);
            }

            list.Add(stringBuilder.ToString());
            return [.. list];
        }
    }

    public string Export()
    {
        List<string> list = [];
        var item = Platform != EnumAccountPlatform.Mobile ? "desktop" : "mobile";
        list.Add(item);
        var list2 = list;
        var item2 = Type switch
        {
            EnumAccountType.Pc4399 => "4399pc",
            EnumAccountType.RandomCom4399 or EnumAccountType.Com4399 => "4399com",
            EnumAccountType.MobileSms => "phone_sms",
            EnumAccountType.MobilePwd => "phone_pwd",
            EnumAccountType.Email163 => "163",
            _ => "cookies"
        };
        list2.Add(item2);
        list.Add(UserId);
        list.Add(Account);
        list.Add(Password);
        list.Add(Cookies);
        list.Add(Notes);
        list.Add(CreateAt.ToString("O"));
        list.Add(LoginAt.ToString("O"));
        var source = list;
        return string.Join('|', source.Select(p => p.ReplaceLineEndings(string.Empty).Replace("|", "\\|")));
    }

    public static async Task<string> Export(IEnumerable<NeteaseAccount> temp)
    {
        var now = DateTime.Now;
        NeteaseAccount[] array = [.. temp];
        App.Logger.Information("Exported {Count} accounts.", array.Length);
        var stringBuilder = new StringBuilder().AppendLine("# Mass Account Export")
            .AppendLine("# Format: Platform|Type|UserId|Account|Password|Cookies|Notes|CreatedAt|LoginAt");
        var handler = new StringBuilder.AppendInterpolatedStringHandler(13, 1, stringBuilder);
        handler.AppendLiteral("# Generated: ");
        handler.AppendFormatted(now, "O");
        var stringBuilder2 = stringBuilder.AppendLine(ref handler).AppendLine()
            .Append(string.Join(Environment.NewLine, array.Select(a => a.Export())));
        var path = Path.Combine(Directory.GetCurrentDirectory(), "data", "export",
            $"export-{now:yyyy-MM-dd_HH-mm-ss}.txt");
        await FileHelper.WriteAllTextAsync(path, stringBuilder2.ToString());
        return path;
    }
}
