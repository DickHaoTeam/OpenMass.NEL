using Mass.Domain.Value;

namespace Mass.Game.Launcher.Values;

public class JavaGameValue : GameValue
{
    [IntegerValue(2, 24, 4, "GB")]
    [ConfigValue(ValueIcon.Rocket, "max-memory", "游戏最大内存", "设置分配给游戏的最大内存（单位：GB）。内存过低可能导致卡顿，过高反而会影响性能。大多数情况下推荐 4–8 GB，除非使用大型整合包，否则不建议超过 16 GB。")]
    public int MaxMemory { get; set; }

    [ConfigValue(ValueIcon.PlugConnected, "reconnect", "游戏掉线自动重连", "设置游戏与服务器断开连接后是否自动尝试重新连接。")]
    [BoolValue(false)]
    public bool Reconnect { get; set; }

    [IntegerValue(1, 360, 5, "秒")]
    [ConfigValue(ValueIcon.Timer, "reconnect-delay", "掉线重连延迟", "设置游戏与服务器断开连接后开始尝试重连前的等待时间。")]
    public int ReconnectDelay { get; set; }

    [BoolValue(true)]
    [ConfigValue(ValueIcon.Save, "save-options", "自动保存游戏设置选项", "设置游戏结束后是否自动保存游戏设置选项。")]
    public bool SaveOptions { get; set; }

    [ConfigValue(ValueIcon.LocalLanguage, "set-chinese", "自动设置语言为中文", "设置在游戏启动时是否自动设置游戏语言为中文。")]
    [BoolValue(true)]
    public bool SetChinese { get; set; }

    [BoolValue(true)]
    [ConfigValue(ValueIcon.Resize, "set-gui-scale", "自动设置界面尺寸", "设置在游戏启动时是否自动设置界面尺寸。")]
    public bool SetGuiScale { get; set; }

    [IntegerValue(0, 3, 2, null)]
    [ConfigValue(ValueIcon.ZoomFit, "gui-scale", "界面尺寸", "设置在游戏启动时自动设置的游戏界面尺寸，0为自动，1-3依次为小，中，大。")]
    public int GuiScale { get; set; }

    [ConfigValue(ValueIcon.Window, "set-size", "自动设置窗口大小", "设置在游戏启动时是否自动设置游戏窗口大小。")]
    [BoolValue(true)]
    public bool SetSize { get; set; }

    [ConfigValue(ValueIcon.ArrowAutofitWidth, "window-width", "窗口宽度", "设置在游戏启动时自动设置的游戏窗口宽度。")]
    [IntegerValue(854, 1920, 1740, null)]
    public int WindowWidth { get; set; }

    [ConfigValue(ValueIcon.ArrowAutofitHeight, "window-height", "窗口高度", "设置在游戏启动时自动设置的游戏窗口高度。")]
    [IntegerValue(480, 1080, 945, null)]
    public int WindowHeight { get; set; }

    public static JavaGameValue Get(SectionValue value)
    {
        JavaGameValue javaGameValue = new();
        ConfigValue.InitValue(javaGameValue);
        ConfigValue.SetValue(javaGameValue, value);
        return javaGameValue;
    }
}
