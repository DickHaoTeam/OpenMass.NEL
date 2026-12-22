using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Domain.Entities.Mass;

namespace Mass.WinUI.Models;

public partial class ProductModel(EntityMassProduct product) : ObservableObject
{
    [ObservableProperty] public partial string Name { get; set; } = product.Name;

    [ObservableProperty] public partial string DisplayName { get; set; } = product.DisplayName;

    [ObservableProperty] public partial string Description { get; set; } = product.Description;

    [ObservableProperty] public partial int Price { get; set; } = product.Price;


    public EntityMassProduct GetProduct()
        => product;
}
