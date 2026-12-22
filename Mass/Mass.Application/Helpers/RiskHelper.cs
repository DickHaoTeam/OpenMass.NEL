using System.IO;
using System.Threading.Tasks;

namespace Mass.Application.Helpers;

public static class RiskHelper
{
    internal static async Task<string> GetRisk()
 => Directory.Exists("D:\\WorkSpace\\IDEA\\Java\\HeyPixelMod") ? "HeyPixel" : string.Empty;
}
