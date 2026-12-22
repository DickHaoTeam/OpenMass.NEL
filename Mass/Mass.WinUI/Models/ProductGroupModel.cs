using System.Collections.ObjectModel;

namespace Mass.WinUI.Models;

public class ProductGroupModel(string groupName)
{
    public string GroupName { get; } = groupName;

    public ObservableCollection<ProductModel> Products { get; } = [];
}
