using System;
using ArgumentException = BarsGroup.CodeGuard.Exceptions.ArgumentException;

namespace Mass.Game.Proxy.Network.Status;

public record Favicon(byte[] IconBytes)
{
    public Favicon(string formatString)
        : this(ToBytes(formatString))
    {
    }

    public override string ToString()
        => "data:image/png;base64," + Convert.ToBase64String(IconBytes);

    private static byte[] ToBytes(string formatString)
    {
        const string prefix = "data:image/png;base64,";
        if (!formatString.StartsWith(prefix))
            throw new ArgumentException("Unknown format", "formatString");
        return Convert.FromBase64String(formatString[prefix.Length..].Replace("\n", ""));
    }
}
