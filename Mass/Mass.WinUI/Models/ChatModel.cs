using CommunityToolkit.Mvvm.ComponentModel;

namespace Mass.WinUI.Models;

public partial class ChatModel : ObservableObject
{
    [ObservableProperty] public partial string Name { get; set; }

    [ObservableProperty] public partial bool IsMyself { get; set; }

    [ObservableProperty] public partial string Message { get; set; }
}
