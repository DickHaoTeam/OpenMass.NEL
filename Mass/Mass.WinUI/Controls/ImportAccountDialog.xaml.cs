using System;
using System.ComponentModel;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Controls;

public sealed partial class ImportAccountDialog : ContentDialog
{
    public ImportAccountDialog()
    {
        InitializeComponent();
        ((ImportAccountViewModel)DataContext).PropertyChanged += OnViewModelPropertyChanged;
        PrimaryButtonClick += OnPrimaryButtonClick;
        Unloaded += (_, _2) => { (DataContext as IDisposable)?.Dispose(); };
    }

    private async void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs e)
    {
        var deferral = e.GetDeferral();
        try
        {
            var importAccountViewModel = (ImportAccountViewModel)DataContext;
            var isLastStep = importAccountViewModel.IsStepDone;
            await importAccountViewModel.PrimaryAsync();
            if (!isLastStep) e.Cancel = true;
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "IsDragging")
        {
            if (!((ImportAccountViewModel)DataContext).IsDragging)
                DragOverlay.Hide();
            else
                DragOverlay.Show();
        }
    }
}
