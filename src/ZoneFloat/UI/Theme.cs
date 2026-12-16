using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;

namespace ZoneFloat.UI;

/// <summary>Widget colours for the dark and light themes.</summary>
internal sealed record Palette(IBrush Back, IBrush Line, IBrush Text, IBrush Muted, IBrush Accent)
{
    private static readonly Palette Dark = Create("#171A24", "#333A4F", "#F1F3F9", "#A0A9BF", "#FFB73D");
    private static readonly Palette Light = Create("#F8F9FC", "#CFD5E3", "#1A1F33", "#59627A", "#8F4E00");

    public static Palette Current =>
        Application.Current?.ActualThemeVariant == ThemeVariant.Light ? Light : Dark;

    private static Palette Create(params string[] c) =>
        new(Brush(c[0]), Brush(c[1]), Brush(c[2]), Brush(c[3]), Brush(c[4]));

    private static IBrush Brush(string hex) => new ImmutableSolidColorBrush(Color.Parse(hex));
}
