using Avalonia;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.DependencyInjection;
using FFMpegCore;
using OnionMedia.Core;
using OnionMedia.Core.Services;

#if WINDOWS
using Windows.Storage;
using Windows.System;
using Microsoft.Toolkit.Uwp.Notifications;

#elif LINUX
using Avalonia.Controls.ApplicationLifetimes;
using DesktopNotifications;
using DesktopNotifications.FreeDesktop;
using Avalonia.Wayland;
#endif

using Velopack;

namespace OnionMedia.Avalonia
{
    internal class Program
    {
        // Initialization code. Don't use any Avalonia, third-party APIs or any
        // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
        // yet and stuff might break.
        [STAThread]
        public static void Main(string[] args)
        {
            VelopackApp.Build().Run();
            Ioc.Default.ConfigureServices(App.DefaultServiceProvider);
            IoC.Default.InitializeServices(App.DefaultServiceProvider);
            RegisterWindowsToastNotifications();
            GlobalFFOptions.Configure(options =>
                options.BinaryFolder = IoC.Default.GetService<IPathProvider>().ExternalBinariesDir);
            App.DefaultServiceProvider.GetService<IFFmpegStartup>().InitializeFormatsAndCodecsAsync()
                .GetAwaiter().GetResult();
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        // Avalonia configuration, don't remove; also used by visual designer.
        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace()
#if WINDOWS
                .With(new Win32PlatformOptions
                {
                    CompositionMode =
 new[] { Win32CompositionMode.WinUIComposition, Win32CompositionMode.DirectComposition, Win32CompositionMode.RedirectionSurface }
                });
#elif LINUX
                .UseWaylandIfAvailable()
                .SetupLinuxNotifications()
                .With(new X11PlatformOptions
                {
                    UseDBusFilePicker = false //disables Portal filepickers from FreeDesktop
                });
#elif MAC
                .With(new AvaloniaNativePlatformOptions { OverlayPopups = true })
                .With(new global::Avalonia.Media.FontManagerOptions { DefaultFamilyName = "Helvetica Neue" });
#endif


        static void RegisterWindowsToastNotifications()
        {
#if WINDOWS
            try
            {
                // Listen to notification activation
                ToastNotificationManagerCompat.OnActivated += async toastArgs =>
                {
                    // Obtain the arguments from the notification
                    ToastArguments args = ToastArguments.Parse(toastArgs.Argument);

                    // Obtain any user input (text boxes, menu selections) from the notification
                    var userInput = toastArgs.UserInput;

                    Debug.WriteLine("Toast activated!");

                    if (args.Contains("action", "play"))
                    {
                        string filepath = args.Get("filepath");
                        Debug.WriteLine(filepath);

                        if (File.Exists(filepath))
                            await Launcher.LaunchUriAsync(new Uri(filepath));
                    }
                    else if (args.Contains("action", "open path"))
                    {
                        string folderpath = Path.GetDirectoryName(args.Get("folderpath"));

                        //Select the new files
                        FolderLauncherOptions folderLauncherOptions = new();
                        if (args.TryGetValue("filenames", out string filenames))
                            foreach (var file in filenames.Split('\n'))
                                folderLauncherOptions.ItemsToSelect.Add(
                                    await StorageFile.GetFileFromPathAsync(Path.Combine(folderpath, file)));

                        if (Directory.Exists(folderpath))
                            await Launcher.LaunchFolderPathAsync(folderpath, folderLauncherOptions);
                    }

                    if (ToastNotificationManagerCompat.WasCurrentProcessToastActivated())
                        Environment.Exit(0);
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
            }
#endif
        }
    }
#if LINUX
    public static class AppBuilderLinuxNotificationExtension
    {
        public static INotificationManager? NotificationManager { get; private set; }

        public static AppBuilder SetupLinuxNotifications(this AppBuilder builder)
        {
            try
            {
                var context = FreeDesktopApplicationContext.FromCurrentProcess();
                var manager = new FreeDesktopNotificationManager(context);

                //Any better way of doing this?
                manager.Initialize().GetAwaiter().GetResult();

                builder.AfterSetup(b =>
                {
                    if (b.Instance.ApplicationLifetime is IControlledApplicationLifetime lifetime)
                    {
                        lifetime.Exit += (s, e) => { manager.Dispose(); };
                    }
                });

                NotificationManager = manager;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Notifications are unavailable: {ex.Message}");
            }

            return builder;
        }

        //Uses the native Wayland backend on Wayland sessions, otherwise Avalonia falls back to X11
        public static AppBuilder UseWaylandIfAvailable(this AppBuilder builder)
            => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) ? builder.UseWayland() : builder;
    }
#endif
}