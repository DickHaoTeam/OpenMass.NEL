using System;
using System.Linq;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Exceptions;
using Mass.Domain.Desktop.Entities;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models.Messages;
using Mass.WinUI.Pages;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace Mass.WinUI.ViewModels;

public partial class MainContentViewModel : ObservableObject
{
    private NavigationView? _navigationView;


    public MainContentViewModel()
    {
        CanDesktopMenuInvoke = Sessions.DesktopUser != null;
        CanMobileMenuInvoke = Sessions.MobileUser != null;
        WeakReferenceMessenger.Default.Register<NavigationMessage>(this, (_, message) =>
        {
            var targetType = message.TargetType;
            if (targetType.FullName != null && targetType.FullName.StartsWith("Mass.WinUI.Pages"))
            {
                var frame = Frame;
                if (frame is not null && frame.Content is FrameworkElement { DataContext: var dataContext })
                {
                    if (!(targetType == typeof(Home)))
                    {
                        if (message.GoBack && (targetType == typeof(Desktop) || targetType == typeof(Mobile)))
                            frame.Navigate(targetType, dataContext, new SlideNavigationTransitionInfo
                            {
                                Effect = SlideNavigationTransitionEffect.FromLeft
                            });
                        else
                            frame.Navigate(targetType, dataContext, new SlideNavigationTransitionInfo
                            {
                                Effect = SlideNavigationTransitionEffect.FromRight
                            });
                    }
                    else
                    {
                        frame.Navigate(targetType);
                    }
                }
            }
        });
        WeakReferenceMessenger.Default.Register<SessionChangedMessage>(this, async (_, _) =>
        {
            CanDesktopMenuInvoke = Sessions.DesktopUser != null;
            CanMobileMenuInvoke = Sessions.MobileUser != null;
            if (Sessions.DesktopUser != null)
            {
                if (SettingsManager.Instance.SelectPage != EnumSelectPage.None)
                {
                    var selectPage = SettingsManager.Instance.SelectPage;
                    var typeFromHandle = selectPage switch
                    {
                        EnumSelectPage.Desktop => typeof(Desktop),
                        EnumSelectPage.Mobile => typeof(Mobile),
                        _ => throw new SwitchExpressionException(selectPage)
                    };

                    WeakReferenceMessenger.Default.Send(new NavigationMessage(typeFromHandle, false));
                }

                EntityUserDetail entityUserDetail;
                try
                {
                    entityUserDetail = await Sessions.DesktopUser.GetUserDetailAsync();
                }
                catch (Exception ex)
                {
                    App.Logger.Error(ex, "Unable to get user detail");
                    GrowlHelper.Error(LocalizationSource.Instance["Common_Error_GetUserInfo"], ex.Message);
                    return;
                }

                if (string.IsNullOrEmpty(entityUserDetail.Name))
                {
                    if (SettingsManager.Instance.SetRandomNickname)
                        while (true)
                        {
                            var nickname = SettingsManager.Instance.GetRandomName();
                            try
                            {
                                await Sessions.DesktopUser.SetNicknameAsync(nickname);
                                GrowlHelper.Success(string.Format(
                                    LocalizationSource.Instance["Common_Message_SetNicknameSuccess"], nickname));
                                App.Logger.Information("Successfully set nickname '{nickname}'", nickname);
                                break;
                            }
                            catch (Exception ex2)
                            {
                                App.Logger.Error(ex2, "Unable to set nickname '{nickname}'", nickname);
                                if (!(ex2 is NeteaseException { NeedRetry: not false })) break;
                            }
                        }
                    else
                        _ = DialogHelper.ShowNicknameSettingDialogAsync();
                }
            }
        });
    }

    private Frame? Frame => _navigationView?.Content as Frame;

    [ObservableProperty] public partial bool CanDesktopMenuInvoke { get; set; }

    [ObservableProperty] public partial bool CanMobileMenuInvoke { get; set; }

    [RelayCommand]
    private void NavigationViewLoaded(object view)
    {
        if (_navigationView == null)
        {
            _navigationView = (NavigationView)view;
            _navigationView.ItemInvoked += ViewItemInvoked;
            Frame!.Navigated += FrameNavigated;
            Frame.Navigate(typeof(Home), null);
        }
    }

    private void FrameNavigated(object sender, NavigationEventArgs e)
    {
        var content = e.Content;
        if (content is DesktopCharacters desktopCharacters)
        {
            desktopCharacters.DataContext = e.Parameter;
        }
        else if (content is MobileCharacter mobileCharacter)
        {
            mobileCharacter.DataContext = e.Parameter;
        }
        else if (content is Desktop desktop)
        {
            if (e.Parameter is DesktopViewModel dataContext2)
                desktop.DataContext = dataContext2;
        }
        else if (content is Mobile mobile && e.Parameter is MobileViewModel dataContext)
        {
            mobile.DataContext = dataContext;
        }

        if (_navigationView?.SelectedItem is not NavigationViewItem) return;
        var navItemName = e.Content switch
        {
            Home => "Home",
            Desktop => "Desktop",
            Mobile => "Mobile",
            Instance => "Instance",
            Settings => "Settings",
            Account => "Account",
            Chat => "Chat",
            _ => null
        };
        if (navItemName != null)
        {
            var navigationViewItem = _navigationView.MenuItems.OfType<NavigationViewItem>()
                .FirstOrDefault(x => x.Name == navItemName);
            if (navigationViewItem != null) _navigationView.SelectedItem = navigationViewItem;
        }
    }

    private void ViewItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        var invokedItemContainer = args.InvokedItemContainer;
        if (invokedItemContainer == null) return;
        var name = invokedItemContainer.Name;
        Type? targetPage = name switch
        {
            "Mobile" => Sessions.HadMobileLogin() ? typeof(Mobile) : null,
            "Desktop" => Sessions.HadDesktopLogin() ? typeof(Desktop) : null,
            "Account" => typeof(Account),
            "Instance" => typeof(Instance),
            "Settings" => typeof(Settings),
            "Chat" => typeof(Chat),
            "Home" => typeof(Home),
            _ => typeof(void)
        };
        if (targetPage == null) return;
        if (targetPage == typeof(void))
        {
            GrowlHelper.Warning(LocalizationSource.Instance["Common_Warning_VersionNotSupported"]);
            return;
        }

        if (Frame!.SourcePageType != targetPage)
        {
            NavigationTransitionInfo infoOverride =
                SettingsManager.Instance.FrameAnimation != EnumFrameAnimation.DrillIn
                    ? new EntranceNavigationTransitionInfo()
                    : new DrillInNavigationTransitionInfo();
            Frame.Navigate(targetPage, name, infoOverride);
        }
    }
}
