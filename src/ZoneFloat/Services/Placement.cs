using Avalonia;

namespace ZoneFloat.Services;

internal static class Placement
{
    /// <summary>
    /// The screen a window belongs to: the one holding its top-left corner, else the one it overlaps
    /// most, else the nearest. The corner decides because it stays put when the window changes size.
    /// </summary>
    public static PixelRect HomeScreen(PixelRect window, IReadOnlyList<PixelRect> screens) =>
        screens.OrderByDescending(s => s.Contains(window.Position))
            .ThenByDescending(s => Overlap(s, window))
            .ThenBy(s => Distance(s, window))
            .First();

    /// <summary>Moves a window fully onto a screen, favouring its top-left corner if it is too big.</summary>
    public static PixelPoint Fit(PixelRect window, PixelRect screen) => new(
        Math.Max(screen.X, Math.Min(window.X, screen.Right - window.Width)),
        Math.Max(screen.Y, Math.Min(window.Y, screen.Bottom - window.Height)));

    private static long Overlap(PixelRect a, PixelRect b)
    {
        long w = Math.Min(a.Right, b.Right) - Math.Max(a.X, b.X), h = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Y, b.Y);
        return w > 0 && h > 0 ? w * h : 0;
    }

    private static double Distance(PixelRect a, PixelRect b)
    {
        double dx = a.Center.X - b.Center.X, dy = a.Center.Y - b.Center.Y;
        return dx * dx + dy * dy;
    }
}
