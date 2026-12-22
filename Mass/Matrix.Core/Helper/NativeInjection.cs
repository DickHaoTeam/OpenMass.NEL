using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Mass.Application.Services;
using Matrix.Core.Java;
using Matrix.Core.Native;

namespace Matrix.Core.Helper;

public static class NativeInjection
{
    public static async Task<NativeConnection> Inject(string serialNumber, string machineCode, string launcherPath,
        string javaPath, string userId, int processId, int parentProcessId, bool packetRedirect = false,
        bool packetRedirectOld = false, bool ghostClient = false, bool hwidSpoof = true, bool moduleBypass = true,
        bool networkBypass = true, bool processBypass = true, int timeoutMs = 20000)
    {
        if (MassService.Instance.User == null) throw new InvalidOperationException("请先登录");
        var stopwatch = Stopwatch.StartNew();
        var result = await NativeConnection.ConnectAsync(await MassService.Instance.ApiRequestAsync<string>(
            "api/desktop/heypixel/native-context", new
            {
                user_id = userId,
                serial_number = serialNumber,
                machine_code = machineCode,
                enable_ghost_client = ghostClient,
                enable_packet_redirect = packetRedirect,
                enable_packet_redirect_old = packetRedirectOld,
                enable_hwid_spoof = hwidSpoof,
                module_bypass = moduleBypass,
                network_bypass = networkBypass,
                process_bypass = processBypass,
                launcher_path = launcherPath,
                java_path = javaPath,
                process_id = parentProcessId
            }), processId, timeoutMs);
        ShadowJavaGame.Logger.Information("Native injection completed pid={Pid} elapsedMs={ElapsedMs}.", processId,
            stopwatch.ElapsedMilliseconds);
        return result;
    }
}
