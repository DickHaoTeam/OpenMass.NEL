using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Services;
using Mass.Domain.Entities.Mass;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Models;
using Mass.WinUI.Models.Messages;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.ViewModels;

public partial class PaymentViewModel : ObservableObject, IDisposable
{
    public PaymentViewModel()
    {
        IsLoading = true;
        ShopDescription = string.Empty;
        Code = string.Empty;
        CustomCoinAmount = 1.0;
        Products = [];
        ProductGroups = [];
        TopUps = [];
        TopUpGroups = [];
        TopUpItems = [];
        PayMethods = [];
        Orders = [];
        MassService.Instance.UserChanged += Update;
        if (MassService.Instance.User != null) Update(MassService.Instance.User);
        TopUpCommand.PropertyChanged += UpdateSelect;
        RedeemCodeCommand.PropertyChanged += UpdateSelect;
        RedeemProductCommand.PropertyChanged += UpdateSelect;
        WeakReferenceMessenger.Default.Register(this, (MessageHandler<object, OrderMessage>)((_, m) =>
        {
            if (!(Order?.Number != m.Number)) CurrentPage = -2;
        }));
        RefreshShopCollectionCommand.Execute(null);
        RefreshHistoryOrderCollectionCommand.Execute(null);
    }

    public bool IsRunning
    {
        get
        {
            if (!TopUpCommand.IsRunning && !RedeemCodeCommand.IsRunning) return RedeemProductCommand.IsRunning;
            return true;
        }
    }

    public bool CanSelect
    {
        get
        {
            if (!IsRunning) return !Ordering;
            return false;
        }
    }

    public bool ShowTabs
    {
        get
        {
            if (!IsLoading) return !Ordering;
            return false;
        }
    }

    [NotifyPropertyChangedFor("ShowTabs")]
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [NotifyPropertyChangedFor("ShowTabs")]
    [NotifyPropertyChangedFor("CanSelect")]
    [ObservableProperty]
    public partial bool Ordering { get; set; }

    [ObservableProperty] public partial int Balance { get; set; }

    [NotifyPropertyChangedFor("HasShopDescription")]
    [ObservableProperty]
    public partial string ShopDescription { get; set; }


    public bool HasShopDescription => !string.IsNullOrEmpty(ShopDescription);

    [ObservableProperty] public partial string Code { get; set; }

    [ObservableProperty] public partial int SelectedIndex { get; set; }

    [ObservableProperty] public partial int CurrentPage { get; set; }

    [ObservableProperty] public partial double CustomCoinAmount { get; set; }

    [ObservableProperty] public partial ObservableCollection<ProductModel> Products { get; set; }

    [ObservableProperty] public partial ObservableCollection<ProductGroupModel> ProductGroups { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor("SelectedProductGroup")]
    public partial int SelectedProductGroupIndex { get; set; }

    [ObservableProperty] public partial int SelectedTopUpTabIndex { get; set; }


    public ProductGroupModel? SelectedProductGroup
    {
        get
        {
            if (SelectedProductGroupIndex < 0 || SelectedProductGroupIndex >= ProductGroups.Count) return null;
            return ProductGroups[SelectedProductGroupIndex];
        }
    }

    [ObservableProperty] public partial ObservableCollection<TopUpModel> TopUps { get; set; }

    [ObservableProperty] public partial ObservableCollection<TopUpGroupModel> TopUpGroups { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor("SelectedTopUpGroup")]
    public partial int SelectedTopUpGroupIndex { get; set; }


    public TopUpGroupModel? SelectedTopUpGroup
    {
        get
        {
            if (SelectedTopUpGroupIndex < 0 || SelectedTopUpGroupIndex >= TopUpGroups.Count) return null;
            return TopUpGroups[SelectedTopUpGroupIndex];
        }
    }

    [ObservableProperty] public partial ObservableCollection<object> TopUpItems { get; set; }

    [ObservableProperty] public partial ObservableCollection<PayMethodModel> PayMethods { get; set; }

    [ObservableProperty] public partial ObservableCollection<HistoryOrderModel> Orders { get; set; }

    [ObservableProperty] public partial OrderModel Order { get; set; }

    public void Dispose() => MassService.Instance.UserChanged -= Update;


    public event Func<InfoBarDelegate>? GetInfoBar;

    private void UpdateSelect(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged("IsRunning");
        OnPropertyChanged("CanSelect");
        OnPropertyChanged("ShowTabs");
    }

    private void Update(EntityMassUser user) => Balance = user.Balance;

    [RelayCommand]
    private async Task TopUp(TopUpArgs? args)
    {
        if (args == null || args.Quantity <= 0 || args.Quantity > 500)
        {
            InfoBar(LocalizationSource.Instance["Payment_Error_InvalidParams"], InfoBarSeverity.Warning);
            return;
        }

        try
        {
            var result = await MassService.Instance.OrderAsync(args.Id, args.Quantity);
            Order = new OrderModel(result)
            {
                Image = QrCodeHelper.GenerateQrCode(result.PayUrl)
            };
            CurrentPage = -1;
            Ordering = true;
            GrowlHelper.Success(string.Format(LocalizationSource.Instance["Payment_Message_OrderCreated"],
                result.Number));
            App.Logger.Information("Successfully created an order, order id: '{OrderId}'.", result.Number);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error top upping.");
            InfoBar(ex.Message, InfoBarSeverity.Error);
        }
    }

    [RelayCommand]
    private async Task RefreshShopCollection()
    {
        try
        {
            var result = await MassService.Instance.GetShopAsync();
            ShopDescription = result.Description ?? string.Empty;
            Products = [with(result.Products.Select(p => new ProductModel(p)))];
            List<ProductGroupModel> list = [];
            Dictionary<string, ProductGroupModel> dictionary = [];
            foreach (var entityMassProduct in result.Products)
            {
                if (!dictionary.TryGetValue(entityMassProduct.DisplayName, out var value))
                {
                    value = new ProductGroupModel(entityMassProduct.DisplayName);
                    list.Add(value);
                    dictionary[entityMassProduct.DisplayName] = value;
                }

                value.Products.Add(new ProductModel(entityMassProduct));
            }

            ProductGroups = [with(list)];
            TopUps = [with(result.TopUps.Select(t => new TopUpModel(t)))];
            List<TopUpGroupModel> list2 = [];
            Dictionary<string, TopUpGroupModel> dictionary2 = [];
            foreach (var entityMassTopUp in result.TopUps)
            {
                if (!dictionary2.TryGetValue(entityMassTopUp.DisplayName, out var value2))
                {
                    value2 = new TopUpGroupModel(entityMassTopUp.DisplayName);
                    list2.Add(value2);
                    dictionary2[entityMassTopUp.DisplayName] = value2;
                }

                value2.TopUps.Add(new TopUpModel(entityMassTopUp));
            }

            TopUpGroups = [with(list2)];
            TopUpItems = [with(TopUps.Cast<object>().Append(new CustomTopUpModel()))];
            PayMethods = [with(result.PayMethods.Select(p => new PayMethodModel(p)))];
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error refreshing products.");
            GrowlHelper.Error(LocalizationSource.Instance["Payment_Error_LoadProducts"], ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task RefreshHistoryOrder(HistoryOrderModel? order)
    {
        if (order == null) return;
        try
        {
            await MassService.Instance.AdjustOrderAsync(order.Id);
            GrowlHelper.Success(LocalizationSource.Instance["Payment_Message_RefillSuccess"]);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error adjust order.");
            GrowlHelper.Error(LocalizationSource.Instance["Payment_Error_RefillFailed"], ex.Message);
        }

        try
        {
            await MassService.Instance.UpdateAsync();
        }
        catch (Exception ex2)
        {
            App.Logger.Error(ex2, "Error refresh user.");
            GrowlHelper.Error(LocalizationSource.Instance["Common_Error_RefreshUser"], ex2.Message);
        }

        RefreshHistoryOrderCollectionCommand.Execute(null);
    }

    [RelayCommand]
    private async Task RefreshHistoryOrderCollection()
    {
        try
        {
            var result = await MassService.Instance.GetHistoryOrderAsync();
            Orders = [with(result.Select(o => new HistoryOrderModel(o)))];
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error refreshing history orders.");
            GrowlHelper.Error(LocalizationSource.Instance["Payment_Error_LoadOrders"], ex.Message);
        }
    }

    [RelayCommand]
    private async Task RedeemProduct(ProductModel? productModel)
    {
        if (productModel == null) return;
        try
        {
            var product = productModel.GetProduct();
            await MassService.Instance.RedeemProductAsync(product.Code);
            InfoBar(LocalizationSource.Instance["Payment_Message_RedeemSuccess"], InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error redeem product.");
            InfoBar(ex.Message, InfoBarSeverity.Error);
        }
    }

    [RelayCommand]
    private async Task RedeemCode()
    {
        var text = Code.Trim();
        if (string.IsNullOrEmpty(text))
        {
            InfoBar(LocalizationSource.Instance["Payment_Error_EnterRedeemCode"], InfoBarSeverity.Warning);
            return;
        }

        try
        {
            await MassService.Instance.RedeemCodeAsync(text);
            InfoBar(LocalizationSource.Instance["Payment_Message_RedeemSuccess"], InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error using redeem code.");
            InfoBar(ex.Message, InfoBarSeverity.Error);
        }
    }

    private void InfoBar(string text, InfoBarSeverity severity = InfoBarSeverity.Informational) =>
        GetInfoBar?.Invoke().InfoBar(text, severity);

    partial void OnSelectedIndexChanged(int value) => CurrentPage = value;

    partial void OnProductGroupsChanged(ObservableCollection<ProductGroupModel> value) => SelectedProductGroupIndex = 0;

    partial void OnTopUpGroupsChanged(ObservableCollection<TopUpGroupModel> value) => SelectedTopUpGroupIndex = 0;
}
