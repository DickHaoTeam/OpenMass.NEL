using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Domain.Entities.Mass;

namespace Mass.WinUI.Models;

public partial class TopUpModel(EntityMassTopUp topUp) : ObservableObject
{
    [ObservableProperty] public partial string Name { get; set; } = topUp.Name;

    [ObservableProperty] public partial string DisplayName { get; set; } = topUp.DisplayName;

    [ObservableProperty] public partial string Description { get; set; } = topUp.Description;

    [ObservableProperty] public partial decimal Price { get; set; } = topUp.Price;

    [ObservableProperty] public partial int Quantity { get; set; } = topUp.Quantity;
}
