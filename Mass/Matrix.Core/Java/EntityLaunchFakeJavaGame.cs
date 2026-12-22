using Mass.Application.Desktop;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;

namespace Matrix.Core.Java;

public record EntityLaunchFakeJavaGame(
    DesktopSession Session,
    string RootPath,
    EnumGameType GameType,
    EnumGameVersion GameVersion,
    string GameId,
    string ServerAddress,
    int ServerPort,
    string Name,
    ShadowJavaGameType Type = ShadowJavaGameType.ShadowClient,
    bool HwidSpoof = true,
    SectionValue? ProxyValue = null);
