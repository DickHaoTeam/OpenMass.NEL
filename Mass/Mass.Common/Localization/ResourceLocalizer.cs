using System.Resources;

namespace Mass.Common.Localization;

public class ResourceLocalizer(ResourceManager resourceManager)
{
    public string this[string key] => resourceManager.GetString(key, LocalizationManager.Culture) ?? key;
}
