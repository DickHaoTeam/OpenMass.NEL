using System;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mass.Application.Desktop.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.ValueObjects;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.ViewModels;

public partial class GameResourceViewModel : ObservableObject, IDisposable
{
    private readonly FileSystemWatcher _watcher = new();

    private string[] _allowPaths = [];

    private string _basePath = string.Empty;

    private string _currentPath = string.Empty;

    private IDesktopGame _game = null!;

    private string _modsPath = string.Empty;

    private string _resourcePacksPath = string.Empty;

    private string _shaderPacksPath = string.Empty;
    private string _tag = string.Empty;


    public GameResourceViewModel()
    {
        CoreResources = [];
        AllResources = [];
        Resources = [];
        SearchText = string.Empty;
        DragDropManager.DragStatusChanged += DragStatusChanged;
        DragDropManager.FilesDropped += FilesDropped;
    }

    [ObservableProperty] public partial ObservableCollection<GameResourceModel> CoreResources { get; set; }

    [ObservableProperty] public partial ObservableCollection<GameResourceModel> AllResources { get; set; }

    [ObservableProperty] public partial ObservableCollection<GameResourceModel> Resources { get; set; }

    [ObservableProperty] public partial bool IsDragging { get; set; }

    [ObservableProperty] public partial string SearchText { get; set; }

    [ObservableProperty] public partial object? SelectedItem { get; set; }

    public void Dispose()
    {
        DragDropManager.DragStatusChanged -= DragStatusChanged;
        DragDropManager.FilesDropped -= FilesDropped;
        _watcher.Created -= FileChanged;
        _watcher.Deleted -= FileChanged;
        _watcher.Renamed -= FileChanged;
        _watcher.Dispose();
        GC.SuppressFinalize(this);
    }

    public void Initialize(IDesktopGame game)
    {
        _game = game;
        _basePath = Path.Combine(Directory.GetCurrentDirectory(), "data", "game", "custom",
            game.GameType == EnumGameType.LanGame
                ? Path.Combine("lan", game.GameVersion.GetVersionName())
                : game.EntityId);
        _modsPath = Path.Combine(_basePath, "mods");
        _resourcePacksPath = Path.Combine(_basePath, "resourcepacks");
        _shaderPacksPath = Path.Combine(_basePath, "shaderpacks");
        DirectoryHelper.Create(_basePath);
        DirectoryHelper.Create(_modsPath);
        DirectoryHelper.Create(_resourcePacksPath);
        DirectoryHelper.Create(_shaderPacksPath);
        _allowPaths = [_modsPath, _resourcePacksPath, _shaderPacksPath];
        _watcher.Path = _basePath;
        _watcher.IncludeSubdirectories = true;
        _watcher.Filters.Add("*.jar");
        _watcher.Filters.Add("*.zip");
        _watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite;
        _watcher.EnableRaisingEvents = true;
        _watcher.Created += FileChanged;
        _watcher.Deleted += FileChanged;
        _watcher.Renamed += FileChanged;
        LoadCoreResourcesCommand.Execute(null);
    }

    private void FileChanged(object sender, FileSystemEventArgs args)
    {
        DispatcherManager.DispatcherRun(() =>
        {
            if (LoadCollectionCommand.CanExecute(null)) LoadCollectionCommand.Execute(null);
        });
    }

    [RelayCommand]
    private void RefreshCollection()
    {
        var searchText = SearchText;
        var flag = !string.IsNullOrWhiteSpace(searchText);
        Resources.Clear();
        foreach (var allResource in AllResources)
            if (!(allResource.Type != _tag) && (!flag || allResource.Name.Contains(searchText) ||
                                                allResource.Description.Contains(searchText)))
                Resources.Add(allResource);
    }

    [RelayCommand]
    private async Task LoadCoreResources()
    {
        if (!Sessions.HadDesktopLogin()) return;
        try
        {
            var result = await Sessions.DesktopUser.GetModHashListAsync(_game.GameType, _game.GameVersion);
            var models = from m in result.Mods
                         select m.ModId
                into n
                         select new GameResourceModel(n,
                             string.Format(LocalizationSource.Instance["GameResource_Label_CoreMod"], n));
            if (_game.GameType == EnumGameType.NetGame)
            {
                var download = await Sessions.DesktopUser.GetItemDownloadAsync(Convert.ToUInt64(_game.EntityId));
                models = models.Concat(from m in download.SubModList
                                       select $"{m}@{(int)download.MasterType}@{(int)download.SubType}"
                    into n
                                       select new GameResourceModel(n,
                                           string.Format(LocalizationSource.Instance["GameResource_Label_ServerMod"], n)));
            }

            CoreResources = [with(models)];
        }
        catch (Exception exception)
        {
            App.Logger.Error(exception, "Unable to load core resources.");
            return;
        }

        App.Logger.Debug("Loaded a total of {Count} core resources.", CoreResources.Count);
        LoadCollectionCommand.Execute(null);
    }

    [RelayCommand]
    private void LoadCollection()
    {
        AllResources =
        [
            with(CoreResources.Concat(from p in _allowPaths.Select(Directory.GetFiles).SelectMany(p => p)
                select new GameResourceModel(p)))
        ];
        App.Logger.Debug("Loaded a total of {Count} custom resources.", AllResources.Count - CoreResources.Count);
        RefreshCollectionCommand.Execute(null);
    }

    [RelayCommand]
    private void OpenFolder() => ProcessHelper.OpenDirectory(_currentPath);

    private void DragStatusChanged(bool isDragging)
    {
        DispatcherManager.DispatcherRun(() => { IsDragging = isDragging; });
    }

    private void FilesDropped(string[] files)
    {
        foreach (var text in files)
        {
            try
            {
                ValidResource(text);
                FileHelper.Copy(text, Path.Combine(_currentPath, Path.GetFileName(text)));
            }
            catch (Exception ex)
            {
                GrowlHelper.Error(
                    string.Format(LocalizationSource.Instance["GameResource_Error_AddFailed"],
                        Path.GetFileNameWithoutExtension(text)), ex.Message);
                continue;
            }

            GrowlHelper.Success(string.Format(LocalizationSource.Instance["GameResource_Message_AddSuccess"],
                Path.GetFileNameWithoutExtension(text)));
        }
    }

    private static void ValidResource(string file)
    {
        if (File.Exists(file))
            try
            {
                using (ZipFile.OpenRead(file))
                {
                    return;
                }
            }
            catch (Exception exception)
            {
                App.Logger.Error(exception, "Not supported resource file.");
                throw new NotSupportedException(LocalizationSource.Instance["GameResource_Error_InvalidResource"]);
            }

        throw new FileNotFoundException(LocalizationSource.Instance["GameResource_Error_FileNotFound"]);
    }

    partial void OnSelectedItemChanged(object? value)
    {
        if (value is NavigationViewItem navigationViewItem)
        {
            _tag = navigationViewItem.Tag.ToString() ?? string.Empty;
            _currentPath = Path.Combine(_basePath, _tag);
            RefreshCollectionCommand.Execute(null);
        }
    }
}
