using System.Collections.ObjectModel;

namespace Mass.WinUI.Models;

public class TopUpGroupModel(string groupName)
{
    public string GroupName { get; } = groupName;

    public ObservableCollection<TopUpModel> TopUps { get; } = [];
}
