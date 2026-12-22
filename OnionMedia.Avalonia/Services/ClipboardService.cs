using System.Threading.Tasks;
using Avalonia.Input.Platform;
using OnionMedia.Avalonia;
using OnionMedia.Core.Services;

namespace OnionMedia.Services
{
    sealed class ClipboardService : IClipboardService
    {
        public async Task SetTextAsync(string text)
        {
            var clipboard = App.MainWindow.Clipboard;
            if (clipboard is not null)
                await clipboard.SetTextAsync(text);
        }
    }
}
