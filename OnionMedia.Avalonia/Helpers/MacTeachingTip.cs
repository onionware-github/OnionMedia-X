#if MAC
using System;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Media;
using FluentAvalonia.UI.Controls;

namespace OnionMedia.Avalonia.Helpers;

internal static class MacTeachingTip
{
    // The TeachingTip popup covers the whole transparent window on macOS, so the tip is replaced by a regular flyout.
    public static void ReplaceWithFlyout(FATeachingTip tip, Control target, INotifyPropertyChanged source, string propertyName, Func<bool> isOpen)
    {
        (tip.Parent as Panel)?.Children.Remove(tip);
        var flyout = new Flyout
        {
            Placement = PlacementMode.Bottom,
            Content = new StackPanel
            {
                MaxWidth = 280,
                Spacing = 4,
                Children =
                {
                    new TextBlock { Text = tip.Title, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                    new TextBlock { Text = tip.Subtitle, TextWrapping = TextWrapping.Wrap }
                }
            }
        };
        source.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != propertyName) return;
            if (isOpen()) flyout.ShowAt(target);
            else flyout.Hide();
        };
    }
}
#endif
