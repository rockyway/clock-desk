using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace ZoneFloat.UI;

/// <summary>
/// A clock face with hands. From 06:00 to 18:00 it is pale with a sun; at night it is indigo with a moon.
/// Everything is drawn in units of the face radius, with flat colours, so a repaint stays cheap over RDP.
/// </summary>
internal sealed class AnalogFace : Control
{
    /// <summary>Faces with a smaller radius leave out the minute marks, which would only blur.</summary>
    private const double MinuteMarkRadius = 64;

    private sealed record Look(IImmutableBrush Face, IImmutableBrush Ink, IImmutableBrush Symbol,
        IImmutableBrush Second, IPen Rim, IPen Hour, IPen Minor)
    {
        public static Look Create(string face, string rim, string ink, string mark, string symbol, string second) =>
            new(Brush(face), Brush(ink), Brush(symbol), Brush(second),
                Pen(rim, 0.03), Pen(ink, 0.04), Pen(mark, 0.016));
    }

    private static readonly Look
        Day = Look.Create("#FBF8F0", "#A9A48F", "#232B4A", "#8C8A85", "#E09A1A", "#D0402B"),
        Night = Look.Create("#2C3768", "#7684C4", "#F3F5FC", "#8E9ACB", "#FFC861", "#FF8A70");

    private static readonly Geometry
        HourHand = Hand(tail: 0, tip: 0.52, baseWidth: 0.13, tipWidth: 0.10),
        MinuteHand = Hand(tail: 0, tip: 0.80, baseWidth: 0.085, tipWidth: 0.055),
        SecondHand = Hand(tail: 0.24, tip: 0.86, baseWidth: 0.030, tipWidth: 0.018),
        Moon = Crescent();

    private static readonly Point Center = default, SymbolCenter = new(0, 0.42);

    private DateTime? _time;
    private bool _seconds;

    /// <param name="time">Null draws an empty face, for a clock whose time zone is unknown.</param>
    public void Update(DateTime? time, bool seconds)
    {
        // Without a second hand the picture changes once a minute, so repaint only then.
        var step = seconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
        if (time is { } t) time = new DateTime(t.Ticks - t.Ticks % step);
        if (time == _time && seconds == _seconds) return;
        _time = time;
        _seconds = seconds;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var r = Math.Min(Bounds.Width, Bounds.Height) / 2;
        if (r <= 0) return;
        var look = _time is { Hour: < 6 or >= 18 } ? Night : Day;

        using var _ = context.PushTransform(
            Matrix.CreateScale(r, r) * Matrix.CreateTranslation(Bounds.Width / 2, Bounds.Height / 2));

        context.DrawEllipse(look.Face, look.Rim, Center, 0.985, 0.985);
        for (var i = 0; i < 60; i++)
        {
            if (i % 5 != 0)
            {
                if (r >= MinuteMarkRadius) Mark(i * 6, 0.88, look.Minor);
            }
            else if (i == 0)
            {
                // A double mark shows which way is up.
                Mark(0, 0.74, look.Hour, -0.045);
                Mark(0, 0.74, look.Hour, 0.045);
            }
            else Mark(i * 6, i % 15 == 0 ? 0.74 : 0.81, look.Hour);
        }
        if (_time is not { } t) return;

        if (look == Night) context.DrawGeometry(look.Symbol, null, Moon);
        else context.DrawEllipse(look.Symbol, null, SymbolCenter, 0.085, 0.085);

        var minutes = t.Minute + t.Second / 60.0;
        Turn((t.Hour % 12 + minutes / 60) * 30, HourHand, look.Ink);
        Turn(minutes * 6, MinuteHand, look.Ink);
        if (_seconds) Turn(t.Second * 6, SecondHand, look.Second);
        context.DrawEllipse(_seconds ? look.Second : look.Ink, null, Center, 0.08, 0.08);
        context.DrawEllipse(look.Face, null, Center, 0.028, 0.028);

        void Mark(double degrees, double from, IPen pen, double x = 0)
        {
            using var turn = context.PushTransform(Rotation(degrees));
            context.DrawLine(pen, new Point(x, -from), new Point(x, -0.92));
        }

        void Turn(double degrees, Geometry hand, IImmutableBrush brush)
        {
            using var turn = context.PushTransform(Rotation(degrees));
            context.DrawGeometry(brush, null, hand);
        }
    }

    private static Matrix Rotation(double degrees) => Matrix.CreateRotation(degrees * Math.PI / 180);

    /// <summary>A tapered hand pointing to 12.</summary>
    private static StreamGeometry Hand(double tail, double tip, double baseWidth, double tipWidth)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        g.BeginFigure(new Point(-baseWidth / 2, tail), true);
        g.LineTo(new Point(-tipWidth / 2, -tip + tipWidth / 2));
        g.ArcTo(new Point(tipWidth / 2, -tip + tipWidth / 2), new Size(tipWidth / 2, tipWidth / 2),
            0, false, SweepDirection.Clockwise);
        g.LineTo(new Point(baseWidth / 2, tail));
        g.EndFigure(true);
        return geometry;
    }

    private static StreamGeometry Crescent()
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        Point top = new(0.045, 0.325), bottom = new(0.045, 0.515);
        g.BeginFigure(top, true);
        g.ArcTo(bottom, new Size(0.105, 0.105), 0, true, SweepDirection.CounterClockwise);
        g.ArcTo(top, new Size(0.1, 0.1), 0, false, SweepDirection.Clockwise);
        g.EndFigure(true);
        return geometry;
    }

    private static ImmutableSolidColorBrush Brush(string hex) => new(Color.Parse(hex));
    private static ImmutablePen Pen(string hex, double width) => new(Brush(hex), width);
}
