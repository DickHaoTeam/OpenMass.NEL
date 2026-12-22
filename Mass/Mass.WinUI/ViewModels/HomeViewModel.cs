using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mass.Application.Services;
using Mass.Common.Helpers;
using Mass.Domain.Entities.Mass;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;

namespace Mass.WinUI.ViewModels;

public partial class HomeViewModel : ObservableObject, IDisposable
{
    public HomeViewModel()
    {
        Username = string.Empty;
        ExpirationTimeText = string.Empty;
        NativeProtocolExpirationTimeText = string.Empty;
        RegistrationTimeText = string.Empty;
        MassService.Instance.UserChanged += Update;
        if (MassService.Instance.User != null) Update(MassService.Instance.User);
    }

    [ObservableProperty] public partial string Username { get; set; }

    [ObservableProperty] public partial int UserId { get; set; }

    [ObservableProperty] public partial int Balance { get; set; }

    [ObservableProperty] public partial string ExpirationTimeText { get; set; }

    [ObservableProperty] public partial string NativeProtocolExpirationTimeText { get; set; }

    [ObservableProperty] public partial string RegistrationTimeText { get; set; }

    public void Dispose()
    {
        MassService.Instance.UserChanged -= Update;
        GC.SuppressFinalize(this);
    }

    [RelayCommand]
    private async Task ShowPaymentDialog() => await DialogHelper.ShowPaymentDialogAsync();

    [RelayCommand]
    private async Task ShowReferralDialog() => await DialogHelper.ShowReferralDialogAsync();

    [RelayCommand]
    private async Task Refresh()
    {
        try
        {
            await MassService.Instance.UpdateAsync();
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error refresh user.");
            GrowlHelper.Error(LocalizationSource.Instance["Common_Error_RefreshUser"], ex.Message);
            return;
        }

        GrowlHelper.Success(LocalizationSource.Instance["Common_Message_RefreshSuccess"]);
    }

    private void Update(EntityMassUser user)
    {
        Username = user.Name;
        UserId = user.Id;
        Balance = user.Balance;
        RegistrationTimeText = TimeHelper.FormatTime(user.CreatedAt);
        ExpirationTimeText = TimeHelper.FormatTime(user.MassExpiredAt);
        NativeProtocolExpirationTimeText = DateTimeHelper.AlmostEqual(user.MassExpiredAt, DateTime.MaxValue)
            ? LocalizationSource.Instance["Home_Label_NativeProtocolFreeWithBasic"]
            : TimeHelper.FormatTime(user.HeypixelExpiredAt);
    }
}
