using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Mass.Application.Event;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.ValueObjects;
using Mass.Game.Launcher.Java;
using Mass.Game.Launcher.Models;
using Matrix.Core.Events;

namespace Matrix.Core.Java;

public class ShadowJavaRpc(ShadowJavaGame game) : JavaRpc(game.Session, game.Type, game.Version, game.ServerAddress,
    game.ServerPort, game.Name)
{
    private int _port;

    private bool _started;

    protected override void RegisterCallBack(EnumGameVersion version)
    {
        base.RegisterCallBack(version);
        if (game.PacketRedirect || game.PacketRedirectOld || game.Headless) AddCallBack(23333, HeadlessClient);
    }

    public override async Task SyncChaChaAsync(RpcCallBack callBack)
    {
        await base.SyncChaChaAsync(callBack);
        if (game.Headless) game.ReportProgress(EnumStepPhase.Wait, ShadowJavaStep.GameProcess, 99);
    }

    public async Task HeadlessClient(RpcCallBack callBack)
    {
        if (game.PacketRedirect)
        {
            var entityHandShakeV = callBack.As<EntityHandShakeV2>();
            switch (entityHandShakeV.First)
            {
                case 0:
                    _port = entityHandShakeV.Second;
                    break;
                case 1:
                    if (!_started)
                    {
                        _started = true;
                        await game.StartProxy(_port);
                    }

                    break;
            }
        }
        else if (!game.PacketRedirectOld)
        {
            if (game.Headless)
            {
                game.ReportProgress(EnumStepPhase.Complete, ShadowJavaStep.GameWindow, 0, $"进程 {game.ProcessId} 已挂载");
                game.HeypixelController = new HeypixelController(game);
                EventBus.Instance.CallBack(new EventGameMounted(game));
            }
        }
        else
        {
            var entityHandShakeV2 = callBack.As<EntityHandShakeV1>();
            await game.StartProxy(entityHandShakeV2.Port);
        }
    }

    public void DoHeypixelAntiCheat(string token)
    {
        if (Writer != null) SendMessage(Writer, (ushort)23333, token);
    }

    public class EntityHandShakeV2
    {
        [JsonPropertyName("first")] public int First { get; set; }

        [JsonPropertyName("second")] public int Second { get; set; }
    }

    public class EntityHandShakeV1
    {
        [JsonPropertyName("port")] public int Port { get; set; }
    }
}
