using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace OnionMedia.Avalonia.MacThemes;

public partial class MacTheme : Styles
{
    public MacTheme() => AvaloniaXamlLoader.Load(this);
}
