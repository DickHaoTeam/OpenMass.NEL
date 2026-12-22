using System;
using System.IO;
using System.Threading.Tasks;
using Mass.Application.Constants;
using Mass.Common.Helpers;
using Mass.Domain.Entities.Mass;
using Mass.WinUI.Helpers;

namespace Mass.WinUI.Managers;

public static class VersionManager
{
    private static readonly string VersionFile = Path.Combine("data", "version.dat");

    public static async Task SynchronizedVersionAsync(EntityMassVersion version)
    {
        try
        {
            var content = PasswordHelper.Encrypt(JsonHelper.Serialize(version));
            await FileHelper.WriteAllBytesAsync(VersionFile, content);
        }
        catch (Exception exception)
        {
            ConfigHelper.Logger.Warning(exception, "Failed to sync Mass version.");
        }
    }

    public static async Task LoadVersionAsync()
    {
        try
        {
            var array = await FileHelper.ReadAllBytesAsync(VersionFile);
            if (array == null) return;
            var entityMassVersion = JsonHelper.Deserialize<EntityMassVersion>(PasswordHelper.Decrypt(array));
            if (entityMassVersion == null) return;
            foreach (var address in entityMassVersion.Addresses) MassStore.MassServers[address.Key] = address.Value;
        }
        catch (Exception exception)
        {
            ConfigHelper.Logger.Warning(exception, "Failed to load Mass version.");
        }
    }
}
