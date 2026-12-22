using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mass.Application.Managers;
using Mass.Game.Launcher.Cpp;
using Mass.Game.Launcher.Java;
using Mass.Game.Proxy;
using Mass.WinUI.Models;
using Matrix.Core.Java;

namespace Mass.WinUI.ViewModels;

public partial class InstanceViewModel : ObservableObject
{
    private List<GameInstanceModel> _allInstances = [];


    public InstanceViewModel()
    {
        Instances = [];
        RefreshCollection();
    }

    [ObservableProperty] public partial int SelectedCategoryIndex { get; set; }

    [ObservableProperty] public partial ObservableCollection<GameInstanceModel> Instances { get; set; }

    private void RefreshCollection()
    {
        _allInstances =
        [
            .. from i in GameInstanceManager.GetAll()
            select new GameInstanceModel(i)
            into x
            orderby x.LaunchTime descending
            select x
        ];
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        Instances =
        [
            with(SelectedCategoryIndex switch
            {
                1 => _allInstances.Where(i => i.Instance is GameProxy),
                2 => _allInstances.Where(i =>
                {
                    var instance = i.Instance;
                    return instance is JavaGame || instance is CppGame;
                }),
                3 => _allInstances.Where(i => i.Instance is ShadowJavaGame),
                _ => _allInstances.AsEnumerable()
            })
        ];
    }

    [RelayCommand]
    public async Task Operation(GameInstanceModel instance) => await instance.Operation();

    [RelayCommand]
    public void CloseInstance(GameInstanceModel instance)
    {
        instance.Close();
        Instances.Remove(instance);
    }

    partial void OnSelectedCategoryIndexChanged(int value) => ApplyFilter();
}
