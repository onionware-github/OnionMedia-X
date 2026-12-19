using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace OnionMedia.Avalonia.MacThemes;

public partial class MacStyles : Styles
{
    public MacStyles() => AvaloniaXamlLoader.Load(this);
}
