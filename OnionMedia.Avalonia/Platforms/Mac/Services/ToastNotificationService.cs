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
/// Shows native macOS notification-center banners via "osascript"/AppleScript.
/// "display notification" doesn't support clickable action buttons like the
/// FreeDesktop or Windows toast APIs do, so notifications are shown as plain
/// informational banners without a "play"/"open folder" action.
/// </summary>
sealed class ToastNotificationService : IToastNotificationService
{
    public void SendConversionDoneNotification(MediaItemModel mediafile, string filepath, string thumbnailpath)
    {
        string body = mediafile.Title;
        if (!string.IsNullOrWhiteSpace(mediafile.FileTags?.Artist))
            body += '\n' + mediafile.FileTags.Artist;

        ShowNotification("conversionDone".GetLocalized("Resources"), body);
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

        ShowNotification("downloadFinished".GetLocalized("Resources"), body);
    }

    public void SendDownloadsDoneNotification(string folderpath, uint amount, IEnumerable<string>? filenames = null)
    {
        ShowNotification("downloadFinished".GetLocalized("Resources"),
            $"{amount} {"videosDownloaded".GetLocalized()}");
    }

    private static void ShowNotification(string title, string body)
    {
        try
        { 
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
