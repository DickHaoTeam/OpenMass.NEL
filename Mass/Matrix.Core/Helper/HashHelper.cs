using System.Security.Cryptography;
using System.Text;
using Mass.Common.Extensions;

namespace Matrix.Core.Helper;

public static class HashHelper
{
    public static string GetIdentifier(string data)
        => SHA256.HashData(Encoding.UTF8.GetBytes(data)).ToHex(true).Substring(0, 8);
}
