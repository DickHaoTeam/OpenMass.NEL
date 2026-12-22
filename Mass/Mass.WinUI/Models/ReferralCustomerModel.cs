using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Common.Localization;
using Mass.Domain.Entities.Mass;
using Mass.WinUI.Localization;

namespace Mass.WinUI.Models;

public partial class ReferralCustomerModel : ObservableObject, IDisposable
{
    public ReferralCustomerModel(EntityMassReferralCustomer entity)
    {
        Name = string.Empty;
        Id = entity.Id;
        Name = entity.Name;
        JoinedAt = entity.JoinedAt;
        TotalCoins = entity.TotalCoins;
        TotalPoints = entity.TotalPoints;
        LocalizationManager.CultureChanged += OnCultureChanged;
    }

    [ObservableProperty] public partial int Id { get; set; }

    [ObservableProperty] public partial string Name { get; set; }

    [ObservableProperty] public partial DateTime JoinedAt { get; set; }

    [ObservableProperty] public partial int TotalCoins { get; set; }

    [ObservableProperty] public partial int TotalPoints { get; set; }


    public string JoinedAtText =>
        LocalizationSource.Instance["Home_Label_RegisteredAt"] + JoinedAt.ToString("yyyy-MM-dd");

    public string TotalCoinsText => TotalCoins + LocalizationSource.Instance["Common_Label_CoinsUnit"];

    public string TotalPointsText => TotalPoints + LocalizationSource.Instance["Common_Label_PointsUnit"];

    public void Dispose()
    {
        LocalizationManager.CultureChanged -= OnCultureChanged;
        GC.SuppressFinalize(this);
    }

    private void OnCultureChanged(object _)
    {
        OnPropertyChanged("JoinedAtText");
        OnPropertyChanged("TotalCoinsText");
        OnPropertyChanged("TotalPointsText");
    }
}
