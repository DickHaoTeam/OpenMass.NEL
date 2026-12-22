using System.Threading.Tasks;
using Mass.Application.Desktop.Models;
using Mass.Domain.Desktop.Entities.Game;
using Mass.Domain.Desktop.Entities.NetGame;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Application.Desktop.Extensions;

public static class ContextNetGameExtensions
{
    public static string GetVersionName(this EnumGameVersion version)
 => version.ToString().Replace("V_", "").Replace('_', '.');

    public static async Task<EntityGameCharacter[]> GetCharactersAsync(this SessionContext<DesktopSession, EntityNetGameItem> context)
 => await context.Session.GetGameCharactersAsync(context.Context.GameType, context.Context.EntityId);

    public static async Task<EntityGameCharacter> AddCharactersAsync(this SessionContext<DesktopSession, EntityNetGameItem> context, string name)
 => await context.Session.AddGameCharacterAsync(context.Context.GameType, name, context.Context.EntityId);
}
