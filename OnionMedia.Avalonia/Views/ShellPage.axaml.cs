using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using FluentAvalonia.Core;
using FluentAvalonia.UI.Controls;
using FluentAvalonia.UI.Media.Animation;
using OnionMedia.Core.Enums;
using OnionMedia.Core.Models;
using OnionMedia.Core.Services;
using OnionMedia.Core.ViewModels;

namespace OnionMedia.Avalonia.Views;

public partial class ShellPage : UserControl, INotifyPropertyChanged
{
    private MediaViewModel MediaViewModel { get; }
    private YouTubeDownloaderViewModel DownloaderViewModel { get; }
    private readonly IPCPower PcPowerService;
    
    private PCPowerOption desiredPowerOption;
    private bool executeOnError;
    private string _glyph;
    private IBrush _brush;
    
    private bool _shutdownTipIsOpen;
    private bool _updateTipIsOpen;
    private bool _updateAvailable;
    private bool _showHeaderPowerBtn;
    private bool _executeOnError;
    private PCPowerOption _powerOption;
    private string _updateVersionText = string.Empty;
    private string _updateActionButtonContent = string.Empty;
    private readonly ISoftwareUpdateService? _softwareUpdateService;

    public event PropertyChangedEventHandler PropertyChanged;
    
    public bool ShutdownTipIsOpen
    {
        get { return _shutdownTipIsOpen; }
        set { SetProperty(ref _shutdownTipIsOpen, value); }
    }

    public bool UpdateTipIsOpen
    {
        get { return _updateTipIsOpen; }
        set { SetProperty(ref _updateTipIsOpen, value); }
    }

    public bool UpdateAvailable
    {
        get { return _updateAvailable; }
        set { SetProperty(ref _updateAvailable, value); }
    }

    public string UpdateVersionText
    {
        get { return _updateVersionText; }
        set { SetProperty(ref _updateVersionText, value); }
    }

    public string UpdateActionButtonContent
    {
        get { return _updateActionButtonContent; }
        set { SetProperty(ref _updateActionButtonContent, value); }
    }

    public bool ShowHeaderPowerButton
    {
        get { return _showHeaderPowerBtn; }
        set { SetProperty(ref _showHeaderPowerBtn, value); }
    }

    public bool ExecuteOnError
    {
        get { return _executeOnError; }
        set { SetProperty(ref _executeOnError, value); }
    }

    public PCPowerOption SelectedPowerOption
    {
        get { return _powerOption; }
        set { SetProperty(ref _powerOption, value); }
    }
    
    public string Glyph
    {
        get { return _glyph; }
        set { SetProperty(ref _glyph, value); }
    }
    
    public IBrush Brush
    {
        get { return _brush; }
        set { SetProperty(ref _brush, value); }
    }
    
    public PCPowerOption[] PowerOptions { get; } = Enum.GetValues<PCPowerOption>().ToArray();
    
    
    public ShellPage()
    {
        InitializeComponent();
        _softwareUpdateService = App.DefaultServiceProvider.GetService<ISoftwareUpdateService>();
        AttachedToVisualTree += ShellPage_OnAttachedToVisualTree;
        var settings = AppSettings.Instance;
        PcPowerService = App.DefaultServiceProvider.GetService<IPCPower>();;
        MediaViewModel = App.DefaultServiceProvider.GetService<MediaViewModel>();;
        DownloaderViewModel = App.DefaultServiceProvider.GetService<YouTubeDownloaderViewModel>();
        MediaViewModel.ConversionDone += ReactToProcessFinish;
        DownloaderViewModel.DownloadDone += ReactToProcessFinish;
#if MAC
        navView.PaneDisplayMode = FANavigationViewPaneDisplayMode.Left;
        navView.IsPaneOpen = true;
        navView.IsPaneToggleButtonVisible = false;
        navView.OpenPaneLength = 220;
        navView.PaneHeader = new Border { Height = 40 };
#endif
        SetPowerIcon();
        App.Current.ActualThemeVariantChanged += (_, _) => SetPowerIcon();
        navView.SelectedItem = (settings.StartPageType is StartPageType.LastOpened && settings.DownloaderPageIsOpen) || settings.StartPageType is StartPageType.DownloaderPage ? downloaderItem : mediaItem;
        previousItem = navView?.SelectedItem as FANavigationViewItem;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async void ShellPage_OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        AttachedToVisualTree -= ShellPage_OnAttachedToVisualTree;
        if (_softwareUpdateService is null)
            return;

        try
        {
            if (!await _softwareUpdateService.CheckForUpdateAsync() || _softwareUpdateService.LatestVersion is not { } latestVersion)
                return;

            var resources = App.DefaultServiceProvider.JsonStringResourceService;
            UpdateVersionText = resources.GetLocalized("updateFlyout.Subtitle", "Resources")
                .Replace("{0}", latestVersion.ToString());
            UpdateActionButtonContent = resources.GetLocalized(
                _softwareUpdateService.SupportsInternalUpdating
                    ? "updateFlyout.InstallAction"
                    : "updateFlyout.ReleaseAction",
                "Resources");
            UpdateAvailable = true;
            UpdateTipIsOpen = true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to check for software updates: {ex}");
        }
    }

    private void UpdateButton_OnTapped(object? sender, TappedEventArgs e) => UpdateTipIsOpen = true;

    private void UpdateFlyout_OnCloseButtonClick(FATeachingTip sender, EventArgs args) => UpdateTipIsOpen = false;

    private async void UpdateFlyout_OnActionButtonClick(FATeachingTip sender, EventArgs args)
    {
        UpdateTipIsOpen = false;
        if (_softwareUpdateService is null)
            return;

        try
        {
            await _softwareUpdateService.StartUpdateProcessAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to start software update: {ex}");
        }
    }

    public void OpenSettings() => navView.SelectedItem = navView.SettingsItem;

    internal string SettingsTitle => (navView.SettingsItem as FANavigationViewItem)?.Content as string ?? "Settings";

    private void NavigationView_OnSelectionChanged(object? sender, FANavigationViewSelectionChangedEventArgs e)
    {
        if (Equals(e.SelectedItem, previousItem)) return;
        AppSettings.Instance.DownloaderPageIsOpen = false;
        if (Equals(e.SelectedItem, mediaItem))
        {
            frame.Navigate(typeof(MediaPage), null, new FASlideNavigationTransitionInfo() {Effect = FASlideNavigationTransitionEffect.FromBottom});
        }
        else if (Equals(e.SelectedItem, downloaderItem))
        {
            frame.Navigate(typeof(DownloaderPage), null, new FASlideNavigationTransitionInfo() {Effect = FASlideNavigationTransitionEffect.FromBottom});
            AppSettings.Instance.DownloaderPageIsOpen = true;
        }
        else
        {
            frame.Navigate(typeof(SettingsPage), null, new FASlideNavigationTransitionInfo() {Effect = FASlideNavigationTransitionEffect.FromBottom});
        }

        previousItem = e.SelectedItem as FANavigationViewItem;
    }
    
    private void ShutdownBtn_OnClick(object sender, RoutedEventArgs e)
    {
        var flyout = this.FindControl<FATeachingTip>("shutdownFlyout");
        flyout.PreferredPlacement = navView.DisplayMode is FANavigationViewDisplayMode.Minimal ? FATeachingTipPlacementMode.TopRight : FATeachingTipPlacementMode.BottomLeft;
        ShutdownTipIsOpen = true;
        var selector = this.FindControl<ComboBox>("actionSelector");
        selector.IsDropDownOpen = true;
        selector.IsDropDownOpen = false;
    }
    
    private void ShutdownBtn_OnTap(object sender, TappedEventArgs e) => this.ShutdownBtn_OnClick(this, null);

    private void ShutdownFlyout_OnCloseButtonClick(FATeachingTip sender, EventArgs args)
    {
        SelectedPowerOption = desiredPowerOption;
        ExecuteOnError = executeOnError;
        ShutdownTipIsOpen = false;
    }

    private void ShutdownFlyout_OnActionButtonClick(FATeachingTip sender, EventArgs args)
    {
        desiredPowerOption = SelectedPowerOption;
        executeOnError = ExecuteOnError;
        ShutdownTipIsOpen = false;
        SetPowerIcon();
    }

    private void NavigationView_OnDisplayModeChanged(object? sender, FANavigationViewDisplayModeChangedEventArgs e)
    {
        ShowHeaderPowerButton = navView.DisplayMode is FANavigationViewDisplayMode.Minimal;
    }

    private void ReactToProcessFinish(object sender, bool errors)
    {
        if  (desiredPowerOption is PCPowerOption.None ||
             (errors && !executeOnError) ||
             (sender is MediaViewModel && DownloaderViewModel.DownloadFileCommand.IsRunning) ||
             (sender is YouTubeDownloaderViewModel && MediaViewModel.StartConversionCommand.IsRunning))
        {
            return;
        }

        switch (desiredPowerOption)
        {
            case PCPowerOption.Shutdown:
                PcPowerService.Shutdown();
                return;

            case PCPowerOption.Hibernate:
                PcPowerService.Hibernate();
                return;

            case PCPowerOption.Sleep:
                PcPowerService.Standby();
                return;
        }
    }
    
    private void SetPowerIcon()
    {
        switch (desiredPowerOption)
        {
            case PCPowerOption.Shutdown:
                Glyph = "\uE7E8";
                Brush = new SolidColorBrush(Colors.OrangeRed);
                return;

            case PCPowerOption.Hibernate:
                Glyph = "\uE823";
                Brush = new SolidColorBrush(Colors.DarkOrange);
                return;

            case PCPowerOption.Sleep:
                Glyph = "\uE708";
                Brush = new SolidColorBrush(Colors.DarkOrange);
                return;

            case PCPowerOption.None:
                Glyph = "\uE7E8";
                Brush = Application.Current.ActualThemeVariant == ThemeVariant.Dark ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Colors.Black);
                return;
        }
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = "")
    {
        if (Equals(field, value))
        {
            return false;
        }
        field = value;
        PropertyChanged?.Invoke(this, new(propertyName));
        return true;
    }

    private FANavigationViewItem? previousItem;
    
    private FANavigationView navView => this.FindControl<FANavigationView>("navigationView");
    private FANavigationViewItem mediaItem => this.FindControl<FANavigationViewItem>("MediaPageItem");
    private FANavigationViewItem downloaderItem => this.FindControl<FANavigationViewItem>("DownloaderPageItem");
    private FAFrame? frame => this.FindControl<FAFrame>("shellFrame");
}