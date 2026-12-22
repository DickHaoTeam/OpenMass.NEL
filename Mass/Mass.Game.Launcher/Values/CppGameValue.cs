using Mass.Domain.Value;

namespace Mass.Game.Launcher.Values;

public class CppGameValue : GameValue
{
    [ConfigValue(ValueIcon.PersonSquare, "skin-path", "自定义皮肤", "设置游戏皮肤，请填写真实存在的皮肤文件位置。")]
    [TextValue("请输入皮肤路径", "resources/game/skin_10000.png")]
    public string SkinPath { get; set; } = string.Empty;

    public static CppGameValue Get(SectionValue value)
    {
        CppGameValue cppGameValue = new();
        ConfigValue.InitValue(cppGameValue);
        ConfigValue.SetValue(cppGameValue, value);
        return cppGameValue;
    }
}
