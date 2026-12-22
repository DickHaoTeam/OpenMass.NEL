using System;
using System.Threading.Tasks;
using Mass.Common.Extensions;
using Mass.Domain.ValueObjects;
using Mass.Game.Launcher;
using Matrix.Core.Helper;
using Serilog;

namespace Matrix.Core.Java;

public class ShadowJavaGameAuthenticator(ShadowJavaGame game) : Authenticator(Logger)
{
    private static ILogger Logger { get; } = Log.Logger.Category("Headless");

    protected override async Task<string> HandleAuthentication(string message)
    {
        try
        {
            var array = message.Split('|');
            if (!(array[0] == "StartGame"))
            {
                Logger.Warning("Invalid authentication data '{Message}'", message);
                return "failed";
            }

            if (array.Length != 2) throw new ArgumentException("StartGame requires a process ID.");
            var processId = int.Parse(array[1]);
            Logger.Information("Heypixel control service registered pid {Pid}.", processId);
            game.ReportProgress(EnumStepPhase.Wait, ShadowJavaStep.GameProcess, 60);
            _ = Task.Run(async () =>
            {
                try
                {
                    var connection = await NativeInjection.Inject(game.SerialNumber, game.MachineCode,
                        game.WPFLauncherPath, game.JavaPath, game.Session.UserId, processId, Environment.ProcessId,
                        game.PacketRedirect, game.PacketRedirectOld, game.Ghost, game.HwidSpoof);
                    game.MountNativeConnection(connection);
                    game.ReportProgress(EnumStepPhase.Wait, ShadowJavaStep.GameProcess, 75);
                }
                catch (Exception exception2)
                {
                    Logger.Error(exception2, "Failed to log in to the authentication service.");
                }
            });
            return "ok";
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to log in to the authentication service.");
            return "failed";
        }
    }
}
