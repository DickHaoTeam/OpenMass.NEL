using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Domain.Entities.Mass;

namespace Mass.WinUI.Models;

public partial class PayMethodModel(EntityMassPayMethod method) : ObservableObject
{
    [ObservableProperty] public partial string Name { get; set; } = method.Name;

    [ObservableProperty] public partial string Id { get; set; } = method.Id;
}
