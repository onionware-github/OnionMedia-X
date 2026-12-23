using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.DependencyInjection;
using FFMpegCore;
using FluentAvalonia.Styling;
using OnionMedia.Avalonia.ViewModels;
using OnionMedia.Avalonia.Views;
using OnionMedia.Core;
using OnionMedia.Core.Models;
using OnionMedia.Core.Services;
using OnionMedia.Services;
using Color = Avalonia.Media.Color;

namespace OnionMedia.Avalonia
{
    public sealed partial class App : Application
    {
        public static MainWindow MainWindow { get; private set; }
        private static readonly Version AssemblyVersion = typeof(App).Assembly.GetName().Version ?? new(0,0,0,0);
        public static readonly SoftwareVersion Version = new(
            (ushort)AssemblyVersion.Major,
            (ushort)AssemblyVersion.Minor,
            (ushort)Math.Max(AssemblyVersion.Build, 0),
            (ushort)Math.Max(AssemblyVersion.Revision, 0));

        internal static readonly ServiceProvider DefaultServiceProvider = new();

        private FluentAvaloniaTheme FluentTheme => Styles.OfType<FluentAvaloniaTheme>().First();

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
#if MAC
            // Placed after FluentAvaloniaTheme so it overrides the standard controls but keeps the FA controls working.
            Styles.Insert(Styles.IndexOf(FluentTheme) + 1, new MacThemes.MacTheme());
            Styles.Add(new MacThemes.MacStyles());
            SetupMacOsMenu();
#endif
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new MainWindow
                {
                };
                MainWindow = (MainWindow)desktop.MainWindow;
                if (DefaultServiceProvider.GetService<IWindowClosingService>() is WindowClosingService closingService)
                    closingService.RegisterWindow(MainWindow);

#if MAC
                global::Avalonia.Threading.Dispatcher.UIThread.Post(LocalizeMacOsMenu, global::Avalonia.Threading.DispatcherPriority.Background);
#endif
                AccentColorChanged();
                UseAccentColorChanged();
                RequestedThemeVariant = CoreToAvaloniaTheme(AppSettings.Instance.SelectedTheme);
                MainWindow.FlowDirection = CoreToAvaloniaFlowDirection(AppSettings.Instance.AppFlowDirection);
                AppSettings.Instance.PropertyChanged += AppSettingsChanged;
            }

            base.OnFrameworkInitializationCompleted();
        }

#if MAC
        private readonly NativeMenuItem preferencesMenuItem = new("Settings…")
        {
            Gesture = new KeyGesture(Key.OemComma, KeyModifiers.Meta)
        };

        // Avalonia creates its default app menu (with "About Avalonia") unless the application already has a menu when the native platform starts, so this must run in Initialize.
        private void SetupMacOsMenu()
        {
            var resources = DefaultServiceProvider.JsonStringResourceService;
            var openSettings = new NativeMenuItem(resources.GetLocalized("Menu_AboutApp", "Resources"));
            openSettings.Click += (_, _) => MainWindow.OpenSettings();
            preferencesMenuItem.Click += (_, _) => MainWindow.OpenSettings();

            // Top-level items without a submenu replace the default entries of the macOS app menu (e.g. "About Avalonia").
            NativeMenu.SetMenu(this, new NativeMenu { openSettings, preferencesMenuItem });
        }
#endif

#if MAC
        // Avalonia adds its standard app menu items (Services, Hide, Quit, ...) with hardcoded English headers.
        private void LocalizeMacOsMenu()
        {
            var resources = DefaultServiceProvider.JsonStringResourceService;
            string Text(string key) => resources.GetLocalized(key, "Resources");
            const string appName = "OnionMedia X";
            preferencesMenuItem.Header = Text("Menu_Settings");

            if (NativeMenu.GetMenu(this) is not { } menu)
                return;
            foreach (var item in menu.Items.OfType<NativeMenuItem>())
            {
                item.Header = item.Header switch
                {
                    "Services" => Text("Menu_Services"),
                    "Hide Others" => Text("Menu_HideOthers"),
                    "Show All" => Text("Menu_ShowAll"),
                    "Quit" => Text("Menu_Quit").Replace("%s", appName),
                    string h when h.StartsWith("Hide ") && h != "Hide Others" => Text("Menu_Hide").Replace("%s", appName),
                    var h => h
                };
            }
        }
#endif

        private void AppSettingsChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(AppSettings.CustomAccentColorHex):
                    AccentColorChanged();
                    return;
                
                case nameof(AppSettings.UseCustomAccentColor):
                    UseAccentColorChanged();
                    return;
                
                case nameof(AppSettings.SelectedTheme):
                    RequestedThemeVariant = CoreToAvaloniaTheme(AppSettings.Instance.SelectedTheme);
                    return;
                
                case nameof(AppSettings.AppFlowDirection):
                    MainWindow.FlowDirection = CoreToAvaloniaFlowDirection(AppSettings.Instance.AppFlowDirection);
                    return;
            }
        }

        private void SetAccentColor(Color? color)
        {
            FluentTheme.CustomAccentColor = color;
#if MAC
            // The macOS theme takes its accent from the system and ignores FluentAvaloniaTheme.CustomAccentColor
            string[] keys = { "SystemAccentColor", "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3", "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3" };
            if (color is null)
            {
                foreach (var key in keys) Resources.Remove(key);
                return;
            }

            var accent = (FluentAvalonia.UI.Media.Color2)color.Value;
            Color[] shades =
            {
                color.Value,
                accent.LightenPercent(-0.15f), accent.LightenPercent(-0.3f), accent.LightenPercent(-0.45f),
                accent.LightenPercent(0.15f), accent.LightenPercent(0.3f), accent.LightenPercent(0.45f)
            };
            for (int i = 0; i < keys.Length; i++)
                Resources[keys[i]] = shades[i];
#endif
        }

        private void UseAccentColorChanged()
        {
            if (AppSettings.Instance.UseCustomAccentColor)
            {
                try
                {
                    var color = ColorTranslator.FromHtml(AppSettings.Instance.CustomAccentColorHex);
                    SetAccentColor(Color.FromArgb(color.A, color.R, color.G, color.B));
                }
                catch (Exception exception)
                {
                    Debug.WriteLine(exception);
                }
                return;
            }
            SetAccentColor(null);
        }

        private void AccentColorChanged()
        {
            if (!AppSettings.Instance.UseCustomAccentColor) return;
            try
            {
                var color = ColorTranslator.FromHtml(AppSettings.Instance.CustomAccentColorHex);
                SetAccentColor(Color.FromArgb(color.A, color.R, color.G, color.B));
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);
            }
        }

        ThemeVariant CoreToAvaloniaTheme(ThemeType theme) => theme switch
        {
            ThemeType.Light => ThemeVariant.Light,
            ThemeType.Dark => ThemeVariant.Dark,
            _=> ThemeVariant.Default
        };

        FlowDirection CoreToAvaloniaFlowDirection(AppFlowDirection direction) => direction switch
        {
            AppFlowDirection.LeftToRight => FlowDirection.LeftToRight,
            AppFlowDirection.RightToLeft => FlowDirection.RightToLeft,
            _=> FlowDirection.LeftToRight
        };
    }
}