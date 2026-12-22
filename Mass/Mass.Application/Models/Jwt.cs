using System;
using System.Security.Cryptography;
using System.Text;
using Mass.Common.Helpers;

namespace Mass.Application.Models;

public class Jwt<THeader, TPayload>
{
    public required THeader Header { get; set; }

    public required TPayload Payload { get; set; }

    public byte[] Signature { get; set; } = [];

    public static Jwt<THeader, TPayload> Parse(string jwtString)
    {
        var array = jwtString.Split('.');
        if (array.Length != 3) throw new ArgumentException("Jwt格式错误");
        var json = Encoding.UTF8.GetString(Jwt.Base64UrlDecode(array[0]));
        var json2 = Encoding.UTF8.GetString(Jwt.Base64UrlDecode(array[1]));
        var signature = Jwt.Base64UrlDecode(array[2]);
        var header = JsonHelper.Deserialize<THeader>(json) ?? throw new ArgumentException("Jwt header is null");
        var payload = JsonHelper.Deserialize<TPayload>(json2) ?? throw new ArgumentException("Jwt payload is null");
        return new Jwt<THeader, TPayload>
        {
            Header = header,
            Payload = payload,
            Signature = signature
        };
    }

    public override string ToString() =>
        $"{Jwt.Base64UrlEncode(JsonHelper.Serialize(Header))}.{Jwt.Base64UrlEncode(JsonHelper.Serialize(Payload))}.{Jwt.Base64UrlEncode(Signature)}";
}

public static class Jwt
{
    public static string Resign(ECDsa key, string jwtString)
    {
        var array = jwtString.Split('.');
        if (array.Length != 3) throw new ArgumentException("Jwt格式错误");
        var text = array[0];
        var text2 = array[1];
        var text3 = text + "." + text2;
        var bytes = Encoding.UTF8.GetBytes(text3);
        var text4 = Base64UrlEncode(key.SignData(bytes, HashAlgorithmName.SHA384));
        return text3 + "." + text4;
    }

    public static string Base64UrlEncode(byte[] input)
    {
        return Convert.ToBase64String(input).Replace("+", "-").Replace("/", "_")
            .TrimEnd('=');
    }

    public static byte[] Base64UrlDecode(string input)
    {
        var text = input.Replace("-", "+").Replace("_", "/");
        var num = 4 - text.Length % 4;
        if (num > 0 && num < 4) text = text.PadRight(text.Length + num, '=');
        return Convert.FromBase64String(text);
    }

    public static string Base64UrlEncode(string input)
        => Base64UrlEncode(Encoding.UTF8.GetBytes(input));
}
