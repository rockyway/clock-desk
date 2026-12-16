using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;

namespace ZoneFloat.UI;

/// <summary>Widget colours for the dark and light themes.</summary>
internal sealed record Palette(IBrush Back, IBrush Line, IBrush Text, IBrush Muted, IBrush Accent,
    IBrush Highlight)
{
    private static readonly Palette Dark = Create("#171A24", "#333A4F", "#F1F3F9", "#A0A9BF", "#FFB73D", "#232838");
    private static readonly Palette Light = Create("#F8F9FC", "#CFD5E3", "#1A1F33", "#59627A", "#8F4E00", "#E9EDF7");

    public static Palette Current =>
        Application.Current?.ActualThemeVariant == ThemeVariant.Light ? Light : Dark;

    private static Palette Create(params string[] c) =>
        new(Brush(c[0]), Brush(c[1]), Brush(c[2]), Brush(c[3]), Brush(c[4]), Brush(c[5]));

    private static IBrush Brush(string hex) => new ImmutableSolidColorBrush(Color.Parse(hex));
}


/// <summary>
/// A colour the user can give a clock. Settings store the name, so never rename or remove one.
/// Both shades have a contrast of at least 4.5:1 against <see cref="Palette.Back"/> in their theme.
/// </summary>
internal sealed record ClockColor(string Name, IImmutableBrush OnDark, IImmutableBrush OnLight)
{
    public static IReadOnlyList<ClockColor> All { get; } =
    [
        Create("Red", "#FF6B6B", "#C41E24"),
        Create("Orange", "#FF9A4D", "#A84600"),
        Create("Yellow", "#F5DC4E", "#756200"),
        Create("Green", "#7BD66A", "#2A7A1C"),
        Create("Teal", "#3CD3C4", "#00736C"),
        Create("Blue", "#6CB0FF", "#1B5FC4"),
        Create("Purple", "#BA9CFF", "#6F3CC8"),
        Create("Pink", "#FF8ACB", "#B8207C"),
    ];

    public IImmutableBrush Current =>
        Application.Current?.ActualThemeVariant == ThemeVariant.Light ? OnLight : OnDark;

    /// <summary>Null when there is no such colour, which means the clock uses the normal theme colours.</summary>
    public static ClockColor? Find(string? name) =>
        All.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

    private static ClockColor Create(string name, string onDark, string onLight) =>
        new(name, new ImmutableSolidColorBrush(Color.Parse(onDark)), new ImmutableSolidColorBrush(Color.Parse(onLight)));
}
