using System;
using System.ComponentModel;
using Mass.Domain.Desktop.Interfaces;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Controls;

public sealed partial class GameResourceDialog : ContentDialog
{
    public GameResourceDialog(IDesktopGame game)
    {
        InitializeComponent();
        var gameResourceViewModel = (GameResourceViewModel)DataContext;
        gameResourceViewModel.Initialize(game);
        gameResourceViewModel.PropertyChanged += OnViewModelPropertyChanged;
        gameResourceViewModel.SelectedItem = NavigationView.MenuItems[0];
        gameResourceViewModel.RefreshCollectionCommand.Execute(null);
        Unloaded += (_, _2) => { (DataContext as IDisposable)?.Dispose(); };
    }

    private void OnViewModelPropertyChanged(object? sender, object e)
    {
        if (((PropertyChangedEventArgs)e).PropertyName == "IsDragging")
        {
            if (((GameResourceViewModel)DataContext).IsDragging)
                DragOverlay.Show();
            else
                DragOverlay.Hide();
        }
    }
}
