using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;
using Avalonia;
using OnionMedia.Core.Models;
using OnionMedia.Core.Services;
using YoutubeDLSharp.Metadata;
using DesktopNotifications;
using DesktopNotifications.FreeDesktop;
using OnionMedia.Core.Extensions;

namespace OnionMedia.Avalonia.Linux.Services;

sealed partial class ToastNotificationService : IToastNotificationService
{
    private INotificationManager? _notificationManager;

    public ToastNotificationService()
    {
        _notificationManager = AppBuilderLinuxNotificationExtension.NotificationManager;
        if (_notificationManager is not null)
            _notificationManager.NotificationActivated += OnNotificationActivated;
    }

    public void SendConversionDoneNotification(MediaItemModel mediafile, string filepath, string thumbnailpath)
    {
        try
        {
            _notificationManager?.ShowNotification(new()
            {
                Title = "conversionDone".GetLocalized("Resources"),
                Body = mediafile.Title + '\n' + mediafile.FileTags.Artist,
                Buttons =
                {
                    new("playFile".GetLocalized("Resources"),
                        JsonSerializer.Serialize(new NotificationAction(new[] { filepath }, true), NotificationJsonContext.Default.NotificationAction)),
                    new("openFolder".GetLocalized("Resources"),
                        JsonSerializer.Serialize(new NotificationAction(new[] { filepath }, false), NotificationJsonContext.Default.NotificationAction))
                }
            });
        }
        catch { Console.WriteLine("Failed to display toast notification."); }
    }

    public void SendConversionsDoneNotification(uint amount)
    {
        try
        {
            _notificationManager?.ShowNotification(new()
            {
                Title = "conversionDone".GetLocalized("Resources"),
                Body = "filesConverted".GetLocalized("Resources").Replace("{0}", amount.ToString())
            });
        }
        catch { Console.WriteLine("Failed to display toast notification."); }
    }

    public void SendDownloadDoneNotification(VideoData video, string path)
    {
        try
        {
            _notificationManager?.ShowNotification(new()
            {
                Title = "downloadFinished".GetLocalized("Resources"),
                Body = video.Title + '\n' + video.Uploader,
                Buttons =
                {
                    new("playFile".GetLocalized("Resources"),
                        JsonSerializer.Serialize(new NotificationAction(new[] { path }, true), NotificationJsonContext.Default.NotificationAction)),
                    new("openFolder".GetLocalized("Resources"),
                        JsonSerializer.Serialize(new NotificationAction(new[] { path }, false), NotificationJsonContext.Default.NotificationAction))
                }
            });
        }
        catch { Console.WriteLine("Failed to display toast notification."); }
    }

    public void SendDownloadsDoneNotification(string folderpath, uint amount, IEnumerable<string>? filenames = null)
    {
        Notification notification = new()
        {
            Title = "downloadFinished".GetLocalized("Resources"),
            Body = $"{amount} {"videosDownloaded".GetLocalized()}"
        };
        var files = new string[] {folderpath};
        if (files.Any())
        {
            notification.Buttons.Add(("openFolder".GetLocalized("Resources"),
                JsonSerializer.Serialize(new NotificationAction(files, false), NotificationJsonContext.Default.NotificationAction)));
        }

        try { _notificationManager?.ShowNotification(notification); }
        catch { Console.WriteLine("Failed to display toast notification."); }
    }

    private void OnNotificationActivated(object? sender, NotificationActivatedEventArgs e)
    {
        Console.WriteLine($"Notification action: {e.ActionId}");
        try
        {
            var action = JsonSerializer.Deserialize(e.ActionId, NotificationJsonContext.Default.NotificationAction);
            if (action?.Files is not { Length: > 0 }) return;

            Console.WriteLine(action.Files[0]);
            //Open folder
            if (!action.OpenFileDirectly)
            {
                Process.Start("xdg-open", $"\"{Path.GetDirectoryName(action.Files[0])}\"");
                return;
            }

            Process.Start("xdg-open", $"\"{action.Files[0]}\"");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"File opening aborted: {ex}");
        }
    }

    public record NotificationAction(string[] Files, bool OpenFileDirectly);
 
    [JsonSerializable(typeof(NotificationAction))]
    private sealed partial class NotificationJsonContext : JsonSerializerContext;
}