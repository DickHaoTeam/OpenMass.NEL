using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Domain.Entities.Mass;
using Microsoft.UI.Xaml.Media;

namespace Mass.WinUI.Models;

public partial class OrderModel(EntityMassOrder order) : ObservableObject
{
    [ObservableProperty] public partial string Name { get; set; } = order.Name;

    [ObservableProperty] public partial string Number { get; set; } = order.Number;

    [ObservableProperty] public partial string PayUrl { get; set; } = order.PayUrl;

    [ObservableProperty] public partial decimal Price { get; set; } = order.Price;

    [ObservableProperty] public partial ImageSource? Image { get; set; }
}
