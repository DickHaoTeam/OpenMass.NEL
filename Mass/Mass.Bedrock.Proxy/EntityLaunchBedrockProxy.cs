using Mass.Application.Mobile;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Bedrock.Proxy;

public record EntityLaunchBedrockProxy(MobileSession Session, string GameId, EnumGameType GameType, string Name, string ServerAddress, int ServerPort);
