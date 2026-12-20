namespace OnionMedia.Core.Services;

public interface IClipboardService
{
    Task SetTextAsync(string text);
}
