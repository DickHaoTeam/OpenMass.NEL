using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Common.Localization;
using Mass.Domain.Entities.Mass;
using Mass.WinUI.Localization;

namespace Mass.WinUI.Models;

public partial class ReferralEarningModel : ObservableObject, IDisposable
{
    public ReferralEarningModel(EntityMassReferralEarning entity)
    {
        Description = string.Empty;
        Id = entity.Id;
        Amount = entity.Amount;
        Description = entity.Description;
        CreatedAt = entity.CreatedAt;
        LocalizationManager.CultureChanged += OnCultureChanged;
    }

    [ObservableProperty] public partial int Id { get; set; }

    [ObservableProperty] public partial int Amount { get; set; }

    [ObservableProperty] public partial string Description { get; set; }

    [ObservableProperty] public partial DateTime CreatedAt { get; set; }


    public bool IsSystem => Amount == 0;

    public bool IsPositive => Amount > 0;

    public bool IsNegative => Amount < 0;

    public string AmountText
    {
        get
        {
            if (Amount <= 0) return $"{Amount}{LocalizationSource.Instance["Common_Label_EnergyUnit"]}";
            return $"+{Amount}{LocalizationSource.Instance["Common_Label_EnergyUnit"]}";
        }
    }

    public void Dispose()
    {
        LocalizationManager.CultureChanged -= OnCultureChanged;
        GC.SuppressFinalize(this);
    }

    private void OnCultureChanged(object _) => OnPropertyChanged("AmountText");
}
