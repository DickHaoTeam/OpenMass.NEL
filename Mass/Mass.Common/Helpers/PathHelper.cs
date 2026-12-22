using System.IO;
using System.Linq;

namespace Mass.Common.Helpers;

public static class PathHelper
{
    public static string Combine(params string?[] paths)
    {
        return Path.Combine([
            .. paths.OfType<string>().Select(p =>
            {
                var num = p.LastIndexOf(':');
                return num > 0 && char.IsLetter(p[num - 1]) ? p.Substring(num - 1) : p;
            })
        ]);
    }
}
