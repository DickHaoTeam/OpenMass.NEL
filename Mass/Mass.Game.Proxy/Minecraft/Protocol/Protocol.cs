using System;
using System.Threading.Tasks;
using Mass.Application.Event;
using Mass.Domain.Value;
using Mass.Game.Proxy.Minecraft.Events;

namespace Mass.Game.Proxy.Minecraft.Protocol;

public abstract class Protocol : IDisposable
{
    [BoolValue(true)]
    [ConfigValue(ValueIcon.ShieldCheckmark, "enabled", "是否启用协议",
        "控制是否启用协议支持。关闭后将不会进行相关协议的初始化与通信，可能导致部分功能不可用。除非明确知道用途，否则建议保持开启。")]
    public bool ProtocolEnabled { get; set; }

    public Minecraft Minecraft { get; private set; } = null!;

    public virtual void Dispose() => GC.SuppressFinalize(this);

    public virtual void Init(Minecraft minecraft) => Minecraft = minecraft;

    [SubscribeEvent]
    public virtual void OnInitialize(EventInitializeProtocol @event)
    {
        @event.SetCanceled(!Task.Run(Initialize).ConfigureAwait(false).GetAwaiter()
            .GetResult());
    }

    protected virtual Task<bool> Initialize()
        => Task.FromResult(true);
}
