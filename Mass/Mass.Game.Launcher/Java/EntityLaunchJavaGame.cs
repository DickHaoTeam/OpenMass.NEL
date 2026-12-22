using Mass.Application.Desktop;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;

namespace Mass.Game.Launcher.Java;

public record EntityLaunchJavaGame(DesktopSession Session, string GameId, EnumGameType GameType, EnumGameVersion GameVersion, string Name, string ServerAddress, int ServerPort, SectionValue GameValue, SectionValue? ProxyValue = null, bool BlockIrcMessages = false);
