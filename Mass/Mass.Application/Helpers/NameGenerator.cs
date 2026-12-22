using System;
using System.Security.Cryptography;
using System.Text;

namespace Mass.Application.Helpers;

public static class NameGenerator
{
    private static readonly string[] Onset =
    [
        "b", "c", "d", "f", "g", "k", "l", "m", "n", "p",
        "r", "s", "t", "v", "z", "th", "dr", "vr", "kr", "x",
        "ry", "ly", "ph", "qu"
    ];

    private static readonly string[] Vowel =
    [
        "a", "e", "i", "o", "u", "ae", "ai", "ea", "io", "ou",
        "ui"
    ];

    private static readonly string[] Coda =
    [
        "n", "r", "s", "th", "x", "z", "l", "m", "nd", "rk",
        "sh", "v", "x"
    ];

    private static readonly string[] RareInsert = ["x", "z", "v", "q", "yx", "zx"];

    private static int R(int max)
        => RandomNumberGenerator.GetInt32(max);

    public static string Generate()
    {
        StringBuilder stringBuilder = new();
        var num = 2 + R(2);
        for (var i = 0; i < num; i++)
        {
            stringBuilder.Append(Onset[R(Onset.Length)]);
            stringBuilder.Append(Vowel[R(Vowel.Length)]);
            stringBuilder.Append(Coda[R(Coda.Length)]);
        }
        if (R(100) < 15)
        {
            var index = R(stringBuilder.Length);
            stringBuilder.Insert(index, RareInsert[R(RareInsert.Length)]);
        }
        var text = stringBuilder.ToString();
        text = char.ToUpper(text[0]) + text[1..];
        if (text.Length > 12)
        {
            text = text[..12];
        }
        return text;
    }
}
