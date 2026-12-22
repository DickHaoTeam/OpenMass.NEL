using System;

namespace Mass.Game.Proxy;

public record EntitySocks5(string Address, int Port, EntitySocks5Account? Account = null)
{
    public static EntitySocks5? Parse(string? format)
    {
        if (format == null) return null;
        var array = format.Split('@');
        string[]? array2 = null;
        string[] array3;
        if (array.Length == 1)
        {
            array3 = array[0].Split(':');
        }
        else if (array.Length == 2)
        {
            array2 = array[0].Split(':');
            array3 = array[1].Split(':');
        }
        else
        {
            throw new FormatException("Socks5格式应为 username:password@ip:port");
        }

        EntitySocks5Account? account = null;
        if (array2 != null)
        {
            if (array2.Length != 2)
                throw new FormatException("Socks5格式应为 username:password@ip:port");
            account = new EntitySocks5Account(array2[0], array2[1]);
        }

        if (array3.Length != 2)
            throw new FormatException("Socks5格式应为 username:password@ip:port");
        if (!int.TryParse(array3[1], out var result))
            throw new FormatException(array3[1] + " is not a valid port number.");
        return new EntitySocks5(array3[0], result, account);
    }
}
