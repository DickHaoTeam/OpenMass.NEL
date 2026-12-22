using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mass.Application.Managers;
using Mass.Application.Models;
using Mass.Domain.Desktop.Interfaces;
using Mass.Game.Launcher.Cpp;
using Mass.Game.Launcher.Java;
using Mass.Game.Proxy;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Matrix.Core.Java;

namespace Mass.WinUI.Models;

public partial class DesktopGameCharacterModel : ObservableObject, IDisposable
{
    public DesktopGameCharacterModel(DesktopGameModel game, IDesktopGameCharacter character)
    {
        Content = string.Empty;
        Game = game;
        Character = character;
        CharacterName = character.Name;
        CreateAt = character.CreateTime;
        GameInstance = GameInstanceManager.Get(Game.Game.EntityId, Character.Name);
        if (GameInstance != null)
        {
            RefreshContent(GameInstance);
            var gameInstance = GameInstance;
            if (gameInstance is GameProxy gameProxy)
                gameProxy.ConnectionChanged += RefreshContent;
            else if (gameInstance is JavaGame javaGame)
                javaGame.GameProgressChanged += RefreshContent;
            else if (gameInstance is CppGame cppGame)
                cppGame.GameProgressChanged += RefreshContent;
            else if (gameInstance is ShadowJavaGame shadowJavaGame)
                shadowJavaGame.GameProgressChanged += RefreshContent;
        }
    }

    private GameInstance? GameInstance { get; }

    private IDesktopGameCharacter Character { get; }

    private DesktopGameModel Game { get; }

    [ObservableProperty] public partial string CharacterName { get; set; }

    [ObservableProperty] public partial string? Content { get; set; }

    [ObservableProperty] public partial DateTimeOffset CreateAt { get; set; }

    [ObservableProperty] public partial bool IsSelected { get; set; }

    public void Dispose()
    {
        if (GameInstance != null)
        {
            var gameInstance = GameInstance;
            if (gameInstance is GameProxy gameProxy)
            {
                gameProxy.ConnectionChanged -= RefreshContent;
            }
            else if (gameInstance is not JavaGame javaGame)
            {
                if (gameInstance is not CppGame cppGame)
                {
                    if (gameInstance is ShadowJavaGame shadowJavaGame)
                        shadowJavaGame.GameProgressChanged -= RefreshContent;
                }
                else
                {
                    cppGame.GameProgressChanged -= RefreshContent;
                }
            }
            else
            {
                javaGame.GameProgressChanged -= RefreshContent;
            }
        }

        GC.SuppressFinalize(this);
    }

    [RelayCommand]
    public void Select() => IsSelected = true;

    [RelayCommand]
    public void SelectUser() => IsSelected = true;

    private void RefreshContent(object instance)
    {
        var instance2 = (GameInstance)instance;
        DispatcherManager.DispatcherRun(() =>
        {
            var content = instance2 is not GameProxy gameProxy
                ? instance2 is not JavaGame javaGame
                    ? instance2 is CppGame cppGame ? cppGame.ToString() :
                    instance2 is ShadowJavaGame shadowJavaGame ? shadowJavaGame.ToString() : ""
                    : javaGame.ToString()
                : $"127.0.0.1:{gameProxy.ProxyPort}{(gameProxy.Connection == null ? string.Empty : " " + LocalizationSource.Instance["Desktop_Label_Connected"])}";
            Content = content;
        });
    }
}
