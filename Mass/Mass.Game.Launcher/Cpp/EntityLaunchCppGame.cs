using Mass.Application.Mobile;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;

namespace Mass.Game.Launcher.Cpp;

public record EntityLaunchCppGame(MobileSession Session, string GameId, EnumGameType GameType, string Name, string ServerAddress, int ServerPort, SectionValue Value);
