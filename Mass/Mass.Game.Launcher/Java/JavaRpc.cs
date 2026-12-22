using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Helpers;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities.Mods;
using Mass.Domain.Desktop.Entities.Skin;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Game.Launcher.Entities.Rpc;
using Mass.Game.Launcher.Models;
using Serilog;

namespace Mass.Game.Launcher.Java;

public class JavaRpc : Rpc
{
    private static ILogger Logger { get; } = Log.Logger.Category("JavaRPC");

    private DesktopSession Session { get; }

    private string ServerAddress { get; }

    private int ServerPort { get; }

    private string CharacterName { get; }

    private EnumGameType Type { get; }

    public JavaRpc(DesktopSession session, EnumGameType type, EnumGameVersion version, string serverAddress, int serverPort, string characterName)
        : base(Logger)
    {
        Session = session;
        ServerAddress = serverAddress;
        ServerPort = serverPort;
        CharacterName = characterName;
        Type = type;
        RegisterCallBack(version);
    }

    protected virtual void RegisterCallBack(EnumGameVersion version)
    {
        AddCallBack(18, CheckPlayerMsgAsync);
        AddCallBack(19, PCycEntityCheckAsync);
        AddCallBack(81, ClientShieldCheckAsync);
        if (version > EnumGameVersion.V_1_18)
        {
            AddCallBack(261, AuthenticationNewVersionAsync);
        }
        AddCallBack(274, GameChatOtherAsync);
        AddCallBack(512, HeartBeatAsync);
        AddCallBack(517, AuthenticationAsync);
        AddCallBack(520, PlayerSkinAsync);
        AddCallBack(530, FilterSalogAsync);
        AddCallBack(1031, PlayerBaseInfoAsync);
        AddCallBack(1298, MsgFilterCheckAsync);
        AddCallBack(4612, LoginGameAsync);
    }

    public async Task ClientShieldCheckAsync(RpcCallBack callBack)
    {
        EntityClientShieldCheck entityClientShieldCheck = callBack.As<EntityClientShieldCheck>();
        callBack.Send((ushort)18, entityClientShieldCheck.Id, entityClientShieldCheck.Content);
    }

    public async Task GameChatOtherAsync(RpcCallBack callBack)
    {
    }

    public async Task FilterSalogAsync(RpcCallBack callBack)
    {
        callBack.Send((ushort)530, "[]");
    }

    public async Task PlayerBaseInfoAsync(RpcCallBack callBack)
    {
    }

    public async Task CheckPlayerMsgAsync(RpcCallBack callBack)
    {
        EntityCheckPlayer entityCheckPlayer = callBack.As<EntityCheckPlayer>();
        callBack.Send((ushort)18, entityCheckPlayer.Length, entityCheckPlayer.Message);
    }

    public async Task PCycEntityCheckAsync(RpcCallBack callBack)
    {
    }

    public async Task AuthenticationNewVersionAsync(RpcCallBack callBack)
    {
        callBack.Send((ushort)1799, ServerAddress, ServerPort, CharacterName);
    }

    public async Task HeartBeatAsync(RpcCallBack callBack)
    {
        Logger.Information("Sending heartbeat packet.");
        callBack.Send((ushort)512, "i'am wpflauncher");
    }

    public async Task AuthenticationAsync(RpcCallBack callBack)
    {
        SendReconnect(callBack.Writer);
    }

    public void SendReconnect()
    {
        if (Writer != null)
        {
            SendReconnect(Writer);
        }
    }

    private void SendReconnect(BinaryWriter writer)
    {
        SendMessage(writer, (ushort)1031, ServerAddress, ServerPort, CharacterName, Type == EnumGameType.LanGame);
    }

    public async Task PlayerSkinAsync(RpcCallBack callBack)
    {
        EntityOtherEnterWorld content = callBack.As<EntityOtherEnterWorld>();
        var userId = UuidHelper.GetUserId(content.Uuid);
        EntityUserSkin? skin = await Session.GetUserSkinAsync(userId.ToString(), Type);
        if (skin == null)
        {
            callBack.Send((ushort)520, content.Name, string.Empty, string.Empty, 0);
            return;
        }
        EntityItemDownload entityItemDownload = await Session.GetItemDownloadAsync(Convert.ToUInt64(skin.SkinId));
        var resourceUrl = entityItemDownload.SubEntities.First().ResourceUrl;
        var imageDir = PathHelper.Combine(AssemblyHelper.Directory, "data", "images");
        var text = await NeteaseDesktop.DownloadPlayerSkinAsync(imageDir, entityItemDownload.ItemId, resourceUrl);
        if (string.IsNullOrEmpty(text))
        {
            callBack.Send((ushort)520, content.Name, string.Empty, string.Empty, 0);
        }
        else
        {
            var text2 = Path.Combine(imageDir, text);
            callBack.Send((ushort)520, content.Name, text2, string.Empty, skin.SkinMode);
            Logger.Information("Loaded Skin {SkinName} to player {PlayerName}({PlayerUuid})", skin.SkinId, content.Name, content.Uuid);
        }
    }

    public async Task MsgFilterCheckAsync(RpcCallBack callBack)
    {
        callBack.Send((ushort)1298, false, 0L, 0L);
    }

    public async Task LoginGameAsync(RpcCallBack callBack)
    {
        Logger.Information("Player successfully logged in.");
    }
}
