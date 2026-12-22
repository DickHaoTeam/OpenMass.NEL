using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Game.Launcher.Java;

public class JavaLog
{
    public readonly string Disconnect;

    public JavaLog(EnumGameVersion version)
    {
        var disconnect = version switch
        {
            EnumGameVersion.V_1_7_10 or EnumGameVersion.V_1_8_9 or EnumGameVersion.V_1_12_2 => "open screennet.minecraft.client.gui.GuiDisconnected",
            EnumGameVersion.V_1_18 or EnumGameVersion.V_1_20 => "set the first button in GuiDisconnected",
            _ => "UNKNOWN",
        };
        Disconnect = disconnect;
    }
}
