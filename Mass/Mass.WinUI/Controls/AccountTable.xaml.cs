using System.Collections.ObjectModel;
using System.Linq;
using Mass.WinUI.Localization;
using Mass.WinUI.Models;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Mass.WinUI.Controls;

public sealed partial class AccountTable : UserControl
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register("ItemsSource",
        typeof(ObservableCollection<AccountModel>), typeof(AccountTable), new PropertyMetadata(null));

    public static readonly DependencyProperty ParentDataContextProperty =
        DependencyProperty.Register("ParentDataContext", typeof(object), typeof(AccountTable),
            new PropertyMetadata(null));

    public AccountTable()
    {
        InitializeComponent();
        TableViewControl.SelectionChanged += OnSelectionChanged;
        ClearSelectionButton.Click += (_, _2) => { TableViewControl.SelectedItems.Clear(); };
        Loaded += OnLoaded;
    }

    public ObservableCollection<AccountModel>? ItemsSource
    {
        get => (ObservableCollection<AccountModel>)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object ParentDataContext
    {
        get => GetValue(ParentDataContextProperty);
        set => SetValue(ParentDataContextProperty, value);
    }

    private void OnSelectionChanged(object sender, object e)
    {
        var count = TableViewControl.SelectedItems.Count;
        SelectionBar.Visibility = count <= 0 ? Visibility.Collapsed : Visibility.Visible;
        SelectionCountText.Text = string.Format(LocalizationSource.Instance["AccountTable_Label_SelectedCount"], count);
        if (ParentDataContext is AccountViewModel accountViewModel)
        {
            var selectedItems = TableViewControl.SelectedItems;
            accountViewModel.SelectedAccounts = selectedItems?.OfType<AccountModel>().ToList() ?? [];
        }
    }

    private void OnLoaded(object sender, object e)
    {
        var itemsSource = ItemsSource;
        if (itemsSource == null || itemsSource.Count != 0) return;
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            var placeholder = new AccountModel(new NeteaseAccount());
            itemsSource.Add(placeholder);
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
            {
                TableViewControl.UpdateLayout();
                DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => { itemsSource.Remove(placeholder); });
            });
        });
    }

    private void OnActionButtonTapped(object sender, object e) => ((TappedRoutedEventArgs)e).Handled = true;
}
