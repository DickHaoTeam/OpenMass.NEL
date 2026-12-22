using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage.Pickers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models;
using WinRT.Interop;

namespace Mass.WinUI.ViewModels;

public partial class ImportAccountViewModel : ObservableObject, IDisposable
{
    private string _filePath = string.Empty;

    public ImportAccountViewModel()
    {
        SelectedFileName = string.Empty;
        ParsedAccounts = [];
        DragDropManager.DragStatusChanged += DragStatusChanged;
        DragDropManager.FilesDropped += FilesDropped;
    }

    [ObservableProperty] public partial bool IsDragging { get; set; }

    [ObservableProperty] public partial ImportStep Step { get; set; }

    [ObservableProperty] public partial string SelectedFileName { get; set; }

    [ObservableProperty] public partial bool HasSelectedFile { get; set; }

    [ObservableProperty] public partial int ParsedCount { get; set; }

    [ObservableProperty] public partial int ImportedCount { get; set; }

    [ObservableProperty] public partial int SkippedCount { get; set; }

    [ObservableProperty] public partial ObservableCollection<AccountModel> ParsedAccounts { get; set; }

    [ObservableProperty] public partial string? ParseErrorMessage { get; set; }


    public bool IsStepSelectFile => Step == ImportStep.SelectFile;

    public bool IsStepPreview => Step == ImportStep.Preview;

    public bool IsStepDone => Step == ImportStep.Done;

    public bool IsPrimaryButtonEnabled
    {
        get
        {
            if (Step == ImportStep.SelectFile) return HasSelectedFile;
            return true;
        }
    }

    public string Title => Step switch
    {
        ImportStep.Preview => LocalizationSource.Instance["ImportAccount_Title_Preview"],
        ImportStep.Done => LocalizationSource.Instance["ImportAccount_Title_Done"],
        ImportStep.SelectFile => LocalizationSource.Instance["ImportAccount_Title_SelectFile"],
        _ => LocalizationSource.Instance["ImportAccount_Title_Default"]
    };

    public string PrimaryButtonText => Step switch
    {
        ImportStep.Preview => LocalizationSource.Instance["ImportAccount_Button_ConfirmImport"],
        ImportStep.SelectFile => LocalizationSource.Instance["ImportAccount_Button_Next"],
        ImportStep.Done => LocalizationSource.Instance["ImportAccount_Button_Done"],
        _ => LocalizationSource.Instance["ImportAccount_Button_Confirm"]
    };

    public void Dispose()
    {
        DragDropManager.DragStatusChanged -= DragStatusChanged;
        DragDropManager.FilesDropped -= FilesDropped;
        GC.SuppressFinalize(this);
    }

    [RelayCommand]
    private async Task SelectFile()
    {
        var fileOpenPicker = new FileOpenPicker
        {
            FileTypeFilter = { ".txt" }
        };
        var windowHandle = WindowNative.GetWindowHandle(App.Current.Window);
        InitializeWithWindow.Initialize(fileOpenPicker, windowHandle);
        var result = await fileOpenPicker.PickSingleFileAsync();
        if (result != null) LoadFile(result.Path);
    }

    public async Task PrimaryAsync()
    {
        switch (Step)
        {
            case ImportStep.SelectFile:
                await ParseFile();
                break;
            case ImportStep.Preview:
                DoImport();
                break;
        }
    }

    private void DoImport()
    {
        var existing = SettingsManager.Instance.Users;
        var list = (from m in ParsedAccounts
                    select m.GetAccount()
            into a
                    where !existing.Contains(a)
                    select a).ToList();
        foreach (var item in list) existing.Add(item);
        SettingsManager.Save();
        ImportedCount = list.Count;
        SkippedCount = ParsedAccounts.Count - list.Count;
        Step = ImportStep.Done;
    }

    private async Task ParseFile()
    {
        try
        {
            var lines = await File.ReadAllLinesAsync(_filePath);
            var list = (from a in lines.Select(NeteaseAccount.Import).OfType<NeteaseAccount>()
                        select new AccountModel(a)).ToList();
            if (list.Count == 0)
            {
                ParseErrorMessage = LocalizationSource.Instance["ImportAccount_Error_NoValidAccount"];
            }
            else
            {
                ParseErrorMessage = null;
                ParsedAccounts = [with(list)];
                ParsedCount = list.Count;
                Step = ImportStep.Preview;
            }
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to parse account file.");
            GrowlHelper.Error(LocalizationSource.Instance["ImportAccount_Error_ParseFailed"], ex.Message);
        }
    }

    private void DragStatusChanged(bool isDragging)
    {
        DispatcherManager.DispatcherRun(() => { IsDragging = isDragging; });
    }

    private void LoadFile(string path)
    {
        SelectedFileName = Path.GetFileName(path);
        HasSelectedFile = true;
        ParseErrorMessage = null;
        _filePath = path;
    }

    private void FilesDropped(string[] files)
    {
        var file = files.FirstOrDefault(f => Path.GetExtension(f).Equals(".txt", StringComparison.OrdinalIgnoreCase));
        if (file != null)
            DispatcherManager.DispatcherRun(() => { LoadFile(file); });
    }

    partial void OnStepChanged(ImportStep value)
    {
        OnPropertyChanged("IsStepSelectFile");
        OnPropertyChanged("IsStepPreview");
        OnPropertyChanged("IsStepDone");
        OnPropertyChanged("Title");
        OnPropertyChanged("PrimaryButtonText");
        OnPropertyChanged("IsPrimaryButtonEnabled");
    }

    partial void OnHasSelectedFileChanged(bool value) => OnPropertyChanged("IsPrimaryButtonEnabled");
}
