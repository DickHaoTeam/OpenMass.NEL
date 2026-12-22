using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Domain.Entities.Mass;
using Mass.WinUI.Localization;

namespace Mass.WinUI.Models;

public partial class HistoryOrderModel(EntityMassHistoryOrder order) : ObservableObject
{
    [ObservableProperty] public partial int Id { get; set; } = order.Id;

    [ObservableProperty] public partial string OrderId { get; set; } = order.OrderId;

    [ObservableProperty] public partial decimal Price { get; set; } = order.Price;

    [ObservableProperty] public partial bool Paid { get; set; } = order.Paid;

    [ObservableProperty] public partial DateTime OrderAt { get; set; } = order.OrderAt;

    [ObservableProperty] public partial DateTime? PayAt { get; set; } = order.PayAt;


    public string PaidText
    {
        get
        {
            if (!Paid) return LocalizationSource.Instance["PaymentDialog_Label_Unpaid"];
            return LocalizationSource.Instance["PaymentDialog_Label_Paid"];
        }
    }

    public string OrderAtText => string.Format(LocalizationSource.Instance["PaymentDialog_Format_OrderAt"], OrderAt);

    public string PayAtText
    {
        get
        {
            if (!PayAt.HasValue) return string.Empty;
            return string.Format(LocalizationSource.Instance["PaymentDialog_Format_PayAt"], PayAt.Value);
        }
    }
}
