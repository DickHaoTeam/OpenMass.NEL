using System.Threading.Tasks;
using Mass.Application.Mobile;
using Mass.Common.Extensions;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Game.Launcher.Models;
using Serilog;

namespace Mass.Game.Launcher.Cpp;

public class CppGameRpc : Rpc
{
    private static ILogger Logger { get; } = Log.Logger.Category("BedrockRPC");

    public CppGameRpc(MobileSession session, EnumGameType type, string serverAddress, int serverPort, string characterName)
        : base(Logger, needCha: true)
    {
        RegisterCallBack();
    }

    private void RegisterCallBack()
    {
        AddCallBack(512, HeartBeatAsync);
        AddCallBack(2577, AuthenticationAsync);
        AddCallBack(3857, PropertyExpandViewAsync);
        AddCallBack(4113, LaunchOrPlayGameAsync);
        AddCallBack(4612, LoginGameAsync);
        AddCallBack(4868, PeAntiCheatMessageAsync);
    }

    public async Task HeartBeatAsync(RpcCallBack callBack)
    {
    }

    public async Task AuthenticationAsync(RpcCallBack callBack)
    {
    }

    public async Task PropertyExpandViewAsync(RpcCallBack callBack)
    {
    }

    public async Task LaunchOrPlayGameAsync(RpcCallBack callBack)
    {
    }

    public async Task LoginGameAsync(RpcCallBack callBack)
    {
    }

    public async Task PeAntiCheatMessageAsync(RpcCallBack callBack)
    {
    }
}
