using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OnionMedia.Core.Models;
using OnionMedia.Core.Services;
using YoutubeDLSharp.Metadata;
using OnionMedia.Core.Extensions;

namespace OnionMedia.Avalonia.Mac.Services;

/// <summary>
/// Shows native macOS notifications with action buttons through UNUserNotificationCenter (see <see cref="MacNotificationCenter"/>).
/// When the app doesn't run from an .app bundle, it falls back to plain banners via "osascript" (no action buttons).
/// </summary>
sealed class ToastNotificationService : IToastNotificationService
{
    public ToastNotificationService()
    {
        MacNotificationCenter.Initialize("playFile".GetLocalized("Resources"), "openFolder".GetLocalized("Resources"));
        MacNotificationCenter.ActionInvoked += OnActionInvoked;
    }

    public void SendConversionDoneNotification(MediaItemModel mediafile, string filepath, string thumbnailpath)
    {
        string body = mediafile.Title;
        if (!string.IsNullOrWhiteSpace(mediafile.FileTags?.Artist))
            body += '\n' + mediafile.FileTags.Artist;

        ShowNotification("conversionDone".GetLocalized("Resources"), body, MacNotificationCenter.FileCategory, filepath);
    }

    public void SendConversionsDoneNotification(uint amount)
    {
        ShowNotification("conversionDone".GetLocalized("Resources"),
            "filesConverted".GetLocalized("Resources").Replace("{0}", amount.ToString()));
    }

    public void SendDownloadDoneNotification(VideoData video, string path)
    {
        string body = video.Title;
        if (!string.IsNullOrWhiteSpace(video.Uploader))
            body += '\n' + video.Uploader;

        ShowNotification("downloadFinished".GetLocalized("Resources"), body, MacNotificationCenter.FileCategory, path);
    }

    public void SendDownloadsDoneNotification(string folderpath, uint amount, IEnumerable<string>? filenames = null)
    {
        ShowNotification("downloadFinished".GetLocalized("Resources"),
            $"{amount} {"videosDownloaded".GetLocalized()}", MacNotificationCenter.FolderCategory, folderpath);
    }

    private static void OnActionInvoked(string actionId, string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            var psi = new ProcessStartInfo("open") { UseShellExecute = false, CreateNoWindow = true };
            if (actionId == MacNotificationCenter.RevealAction) psi.ArgumentList.Add("-R");
            else if (actionId != MacNotificationCenter.PlayAction && actionId != MacNotificationCenter.OpenFolderAction) return;
            psi.ArgumentList.Add(path);
            Process.Start(psi);
        }
        catch { Debug.WriteLine("File opening aborted"); }
    }

    private static void ShowNotification(string title, string body, string? category = null, string? path = null)
    {
        try
        {
            if (MacNotificationCenter.IsAvailable)
            {
                MacNotificationCenter.Show(title ?? string.Empty, body ?? string.Empty, category, path);
                return;
            }

            var psi = new ProcessStartInfo("osascript")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-e");
            psi.ArgumentList.Add("on run argv\ndisplay notification (item 2 of argv) with title (item 1 of argv)\nend run");
            psi.ArgumentList.Add(title ?? string.Empty);
            psi.ArgumentList.Add(body ?? string.Empty);
            Process.Start(psi);
        }
        catch { Console.WriteLine("Failed to display toast notification."); }
    }
}
