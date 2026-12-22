using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mass.Application.Services;
using Mass.Domain.Entities.Mass;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Models;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.ViewModels;

public partial class ReferralViewModel : ObservableObject, IDisposable
{
    public ReferralViewModel()
    {
        Username = string.Empty;
        InviteCode = string.Empty;
        InviteUrl = string.Empty;
        IsLoading = true;
        Earnings = [];
        Customers = [];
        RedeemOptions = [];
        MassService.Instance.UserChanged += OnUserChanged;
        if (MassService.Instance.User != null) OnUserChanged(MassService.Instance.User);
        RefreshCommand.Execute(null);
    }

    [ObservableProperty] public partial string Username { get; set; }

    [ObservableProperty] public partial int UserId { get; set; }

    [ObservableProperty] public partial string InviteCode { get; set; }

    [ObservableProperty] public partial string InviteUrl { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor("CanRedeem")]
    public partial int TotalPoints { get; set; }

    [ObservableProperty] public partial int CustomerCount { get; set; }


    public bool CanRedeem => TotalPoints >= 200;

    [ObservableProperty] public partial bool IsLoading { get; set; }

    [ObservableProperty] public partial int SelectedIndex { get; set; }

    [ObservableProperty] public partial ObservableCollection<ReferralEarningModel> Earnings { get; set; }

    [ObservableProperty] public partial ObservableCollection<ReferralCustomerModel> Customers { get; set; }

    [ObservableProperty] public partial ObservableCollection<ReferralRedeemOption> RedeemOptions { get; set; }

    public void Dispose()
    {
        MassService.Instance.UserChanged -= OnUserChanged;
        GC.SuppressFinalize(this);
    }


    public event Func<InfoBarDelegate>? GetInfoBar;

    [RelayCommand]
    private async Task Refresh()
    {
        IsLoading = true;
        try
        {
            var result = await MassService.Instance.GetReferralProductsAsync();
            RedeemOptions = [with(result.Select(ReferralRedeemOption.FromEntity))];
        }
        catch (Exception exception)
        {
            App.Logger.Error(exception, "Failed to get the redemption item list.");
        }

        try
        {
            var result2 = await MassService.Instance.GetReferralInfoAsync();
            InviteCode = result2.InviteCode;
            InviteUrl = result2.InviteUrl;
            TotalPoints = result2.TotalPoints;
            CustomerCount = result2.CustomerCount;
            Earnings = [with(result2.Earnings.Select(e => new ReferralEarningModel(e)))];
            Customers = [with(result2.Customers.Select(c => new ReferralCustomerModel(c)))];
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to get referral information.");
            InfoBar(ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void CopyText(string? text)
    {
        DataPackage dataPackage = new();
        dataPackage.SetText(text);
        Clipboard.SetContent(dataPackage);
        InfoBar(LocalizationSource.Instance["Common_Success_CopiedToClipboard"], InfoBarSeverity.Success);
    }

    [RelayCommand]
    private void CopyInviteCode()
    {
        DataPackage dataPackage = new();
        dataPackage.SetText(InviteCode);
        Clipboard.SetContent(dataPackage);
        InfoBar(LocalizationSource.Instance["Referral_Success_InviteCodeCopied"], InfoBarSeverity.Success);
    }

    [RelayCommand]
    private void CopyInviteUrl()
    {
        DataPackage dataPackage = new();
        dataPackage.SetText(InviteUrl);
        Clipboard.SetContent(dataPackage);
        InfoBar(LocalizationSource.Instance["Referral_Success_InviteUrlCopied"], InfoBarSeverity.Success);
    }

    [RelayCommand]
    private async Task RedeemSelf(string? productCode)
    {
        if (string.IsNullOrEmpty(productCode)) return;
        try
        {
            await MassService.Instance.RedeemReferralSelfAsync(productCode);
            InfoBar(LocalizationSource.Instance["Payment_Message_TopUpSuccess"], InfoBarSeverity.Success);
            await RefreshCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed redeem referral self");
            InfoBar(ex.Message, InfoBarSeverity.Error);
        }
    }

    [RelayCommand]
    private async Task RedeemPoints(string? productCode)
    {
        if (string.IsNullOrEmpty(productCode)) return;
        if (TotalPoints < 200)
        {
            InfoBar(LocalizationSource.Instance["Referral_Warning_InsufficientPoints"], InfoBarSeverity.Warning);
            return;
        }

        try
        {
            var result = await MassService.Instance.RedeemReferralPointsAsync(productCode);
            var exportDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "export");
            Directory.CreateDirectory(exportDir);
            var fileName = $"redeem-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt";
            await File.WriteAllTextAsync(Path.Combine(exportDir, fileName), result.Code);
            DataPackage dataPackage = new();
            dataPackage.SetText(result.Code);
            Clipboard.SetContent(dataPackage);
            InfoBar(LocalizationSource.Instance["Referral_Success_RedeemCard"] + fileName, InfoBarSeverity.Success);
            await RefreshCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to redeem referral points");
            InfoBar(ex.Message, InfoBarSeverity.Error);
        }
    }

    private void OnUserChanged(EntityMassUser user)
    {
        Username = user.Name;
        UserId = user.Id;
    }

    private void InfoBar(string text, InfoBarSeverity severity = InfoBarSeverity.Informational) =>
        GetInfoBar?.Invoke().InfoBar(text, severity);
}
