using Mass.Application.Desktop;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;

namespace Mass.Game.Proxy;

public record EntityLaunchGameProxy(
    DesktopSession Session,
    string GameId,
    EnumGameType GameType,
    EnumGameVersion GameVersion,
    string ModHashList,
    string Name,
    string ServerAddress,
    int ServerPort)
{
    public EntitySocks5? Socks5 { get; set; }

    public SectionValue? Value { get; set; }

    public bool IsGame { get; set; }
}
