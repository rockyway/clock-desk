using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace ZoneFloat.UI;

internal static class Ui
{
    public static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    public const string Add = "", Settings = "", Minimize = "", Close = "",
        Analog = "", Digital = "", Up = "", Down = "", Remove = "", Style = "\uE790",
        Pin = "\uE707", Sun = "\uE706", Moon = "\uE708", Update = "\uE896", Mute = "\uE74F";

    /// <summary>A missing font falls through to the next one in the list.</summary>
    public static FontFamily Mono(string preferred) => new($"{preferred}, Cascadia Mono, Consolas, Courier New");

    public static Button IconButton(string glyph, string name, Action action, double size = 26)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = glyph, FontFamily = IconFont, FontSize = size * 0.42 },
            Width = size,
            Height = size,
            Padding = default,
            Background = Brushes.Transparent,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        button.Resources["ButtonBackgroundDisabled"] = Brushes.Transparent;
        ToolTip.SetTip(button, name);
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => action();
        return button;
    }

    /// <summary>Gives a dialog the widget's background and closes it on Esc.</summary>
    public static void SetUpDialog(Window window)
    {
        window.Background = Palette.Current.Back;
        window.ActualThemeVariantChanged += (_, _) => window.Background = Palette.Current.Back;
        window.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            window.Close();
        };
    }
}
