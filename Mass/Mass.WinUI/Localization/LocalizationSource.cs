using System.ComponentModel;
using System.Resources;
using Mass.Common.Localization;

namespace Mass.WinUI.Localization;

public class LocalizationSource : INotifyPropertyChanged
{
    public static readonly LocalizationSource Instance = new();

    private static readonly ResourceManager ResourceManager =
        new("Mass.WinUI.Localization.Strings", typeof(LocalizationSource).Assembly);

    private readonly ResourceLocalizer _loc = new(ResourceManager);

    public LocalizationSource()
    {
        LocalizationManager.CultureChanged += _ =>
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        };
    }

    public string this[string key] => _loc[key];

    public event PropertyChangedEventHandler? PropertyChanged;
}
