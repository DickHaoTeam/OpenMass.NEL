using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Game.Launcher.Java.Option;

public class JavaGameOptionKey
{
    public JavaGameOptionKey(EnumGameVersion version)
    {
    }

    public readonly string ResourcePacks = "resourcePacks";

    public readonly string Language = "lang";

    public readonly string WindowWidth = "overrideWidth";

    public readonly string WindowHeight = "overrideHeight";

    public readonly string GuiScale = "guiScale";

    public readonly string AutoJump = "autoJump";

    public readonly string Narrator = "narrator";

    public readonly string OnboardAccessibility = "onboardAccessibility";
}
