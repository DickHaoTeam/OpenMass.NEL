using System;
using System.IO;
using System.Threading.Tasks;
using Mass.Application.Services;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Protocols.Heypixel.AntiCheat;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public static class MassServiceExtensions
{
    public static HeypixelReflectCheckResult ReflectCheck(this MassService massService, string action)
    {
        if (massService.User == null) throw new InvalidOperationException("请先登录");
        return massService
            .ApiRequestAsync<HeypixelReflectCheckResult>("api/desktop/heypixel/reflect-check", new { action })
            .GetAwaiter().GetResult();
    }

    public static async Task<HeypixelHwid> GetHeypixelSession(this MassService massService, string name, string uuid,
        string userId)
    {
        if (massService.User != null)
            return await massService.ApiRequestAsync<HeypixelHwid>("api/desktop/heypixel/session-info", new
            {
                name,
                uuid,
                user_id = userId,
                driver = OperatingSystem.IsWindows() ? Path.GetPathRoot(NeteaseHelper.DownloadPath) : null
            });
        throw new InvalidOperationException("请先登录");
    }

    public static async Task<HeypixelRequestDto> GetHeypixelAntiCheat(this MassService massService, string userId,
        string url, string payload, string context)
    {
        if (massService.User == null) throw new InvalidOperationException("请先登录");
        return await massService.ApiRequestAsync<HeypixelRequestDto>("api/desktop/heypixel/anti-cheat", new
        {
            url,
            payload,
            context,
            user_id = userId
        });
    }
}
