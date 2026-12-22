using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Mass.Application.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Entities.Netease.Opt;
using Mass.Domain.ValueObjects;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Parameters;
using RestSharp;

namespace Mass.Application.Netease;

public partial class NeteaseOptSdk(string gameId, string key) : IDisposable
{
    private List<Regex>? _intercept;

    private List<Regex>? _nickname;

    private List<Regex>? _remind;

    private List<Regex>? _replace;

    private List<Regex>? _shield;

    public static NeteaseOptSdk X19 { get; } = new NeteaseOptSdk("x19", "c42bf7f39d479999");

    public static NeteaseOptSdk G79 { get; } = new NeteaseOptSdk("android_g79", "c42bf7f39d476db3");

    public RestClient Client { get; } = new();

    public async Task InitBox()
    {
        var urlOne = (await Client.ExecuteAsync<EntityOptInitBox>(new RestRequest("http://optsdk.gameyw.netease.com/initbox_" + gameId + ".html", Method.Post).AddStringBody(Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonHelper.Serialize(new EntityOptInitBoxDto
        {
            Info = new EntityOptInfo
            {
                GameId = gameId
            }
        }))), ContentType.FormUrlEncoded))).EnsureSuccessStatusCode().UrlOne;
        var entityOpt = JsonHelper.Deserialize<EntityOpt>(Decrypt((await Client.ExecuteAsync(new RestRequest(urlOne))).EnsureSuccessStatusCode()))
            ?? throw new InvalidOperationException("Failed to deserialize OptSdk configuration.");
        _intercept = LoadRegex(entityOpt.Regex.Intercept);
        _nickname = LoadRegex(entityOpt.Regex.Nickname);
        _remind = LoadRegex(entityOpt.Regex.Remind);
        _replace = LoadRegex(entityOpt.Regex.Replace);
        _shield = LoadRegex(entityOpt.Regex.Shield);
    }

    public (EnumOptStatus Status, string? Result) Review(string words)
    {
        if (string.IsNullOrEmpty(words))
        {
            return (Status: EnumOptStatus.None, Result: words);
        }
        List<Regex>? intercept = _intercept;
        if (intercept != null && intercept.Any((Regex regex) => regex.IsMatch(words)))
        {
            return (Status: EnumOptStatus.Intercept, Result: null);
        }
        EnumOptStatus item = EnumOptStatus.None;
        if (ProcessMasking(_remind))
        {
            item = EnumOptStatus.Remind;
        }
        ProcessMasking(_shield);
        ProcessMasking(_replace);
        return (Status: item, Result: words);
        bool ProcessMasking(List<Regex>? regexes)
        {
            return regexes?.Any((Regex regex) =>
            {
                if (regex.IsMatch(words))
                {
                    words = regex.Replace(words, (Match m) => new string('*', m.Length));
                    return true;
                }
                return false;
            }) ?? false;
        }
    }

    private static List<Regex> LoadRegex(Dictionary<string, string> dictionary)
 => [.. dictionary.Select((KeyValuePair<string, string> kvp) => new Regex(kvp.Value))];

    [GeneratedRegex(@"\\x\{([0-9a-fA-F]+)\}", RegexOptions.Compiled)]
    private static partial Regex PcreRegex();

    private string Decrypt(string base64)
    {
        var array = Convert.FromBase64String(base64);
        RC4Engine rC4Engine = new();
        rC4Engine.Init(forEncryption: false, new KeyParameter(Encoding.UTF8.GetBytes(key)));
        rC4Engine.ProcessBytes(array, 0, array.Length, array, 0);
        var input = Encoding.UTF8.GetString(array);
        return PcreRegex().Replace(input, (Match match) =>
        {
            var value = match.Groups[1].Value;
            return (value.Length > 4) ? string.Join("", from c in char.ConvertFromUtf32(Convert.ToInt32(value, 16))
                                                        select $"\\u{c:x4}") : ("\\u" + value.PadLeft(4, '0').ToLower());
        });
    }

    public void Dispose()
    {
        Client.Dispose();
        GC.SuppressFinalize(this);
    }
}
