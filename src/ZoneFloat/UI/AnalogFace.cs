using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using ZoneFloat.Models;

namespace ZoneFloat.UI;

/// <summary>
/// A clock face with hands. The face is pale in the light theme and dark in the dark theme; a sun (06:00 to 18:00)
/// or a moon tells day from night.
/// Everything is drawn in units of the face radius, with flat colours, so a repaint stays cheap over RDP.
/// </summary>
internal sealed class AnalogFace : Control
{
    /// <summary>Faces with a smaller radius leave out the minute marks, which would only blur.</summary>
    private const double MinuteMarkRadius = 64;

    private const double SymbolRadius = 0.085;

    private static readonly Point Center = default, SymbolCenter = new(0, 0.42);
    private static readonly Geometry Moon = Crescent();
    private static readonly Design?[] Designs = new Design?[Enum.GetValues<FaceStyle>().Length];

    private readonly Design _design;
    private readonly IImmutableBrush? _accentByDay, _accentByNight;
    private DateTime? _time;
    private bool _seconds;

    /// <param name="accent">The clock's own colour, for the second hand only, so the face keeps its own design.</param>
    public AnalogFace(FaceStyle style = FaceStyle.Classic, IImmutableBrush? accent = null)
    {
        _design = DesignFor(style);
        if (accent is null) return;
        // The face may be pale in the dark theme and dark in the light one, so use the shade of the
        // same colour that suits the face.
        var color = ClockColor.All.FirstOrDefault(c => c.OnDark == accent || c.OnLight == accent);
        _accentByDay = color?.OnLight ?? accent;
        _accentByNight = color?.OnDark ?? accent;
    }

    /// <summary>Without a second hand, the hands move to the next minute during the last seconds of this one.</summary>
    public const int GlideSeconds = 3;

    /// <summary>How often the picture is redrawn while the hands glide: about 30 times a second.</summary>
    public const long FrameTicks = TimeSpan.TicksPerSecond / 30;

    /// <returns>How far the hands have moved towards the next minute, from 0 to 1, easing in and out.</returns>
    private static double Glide(DateTime t)
    {
        var x = Math.Clamp((t.Second + t.Millisecond / 1000.0 - (60 - GlideSeconds)) / GlideSeconds, 0, 1);
        return x * x * (3 - 2 * x);
    }

    /// <param name="time">Null draws an empty face, for a clock whose time zone is unknown.</param>
    public void Update(DateTime? time, bool seconds)
    {
        // Without a second hand the picture changes once a minute, so repaint only then,
        // except while the hands glide to the next minute.
        var step = seconds ? TimeSpan.TicksPerSecond
            : time is { Second: >= 60 - GlideSeconds } ? FrameTicks : TimeSpan.TicksPerMinute;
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
        var night = _time is { Hour: < 6 or >= 18 };
        // The face follows the app theme. Only the sun or moon says whether it is day there.
        var dark = Application.Current?.ActualThemeVariant != ThemeVariant.Light;
        var look = dark ? _design.Night : _design.Day;

        using var _ = context.PushTransform(
            Matrix.CreateScale(r, r) * Matrix.CreateTranslation(Bounds.Width / 2, Bounds.Height / 2));

        const double edge = 0.985;
        var rim = look.Rim;
        var worn = _design.Wear.Length > 0;
        context.DrawEllipse(look.Dial ?? look.Face, worn ? null : rim, Center, edge, edge);
        foreach (var wear in _design.Wear) context.DrawGeometry(dark ? wear.Night : wear.Day, null, wear.Shape);
        if (worn) context.DrawEllipse(null, rim, Center, edge, edge); // covers wear that reaches the edge
        if (_design.MinuteMarks is { } minuteMarks && r >= MinuteMarkRadius)
            context.DrawGeometry(look.Mark, null, minuteMarks);
        context.DrawGeometry(look.Ink, null, _design.HourMarks);
        foreach (var chip in _design.Chips) context.DrawGeometry(dark ? chip.Night : chip.Day, null, chip.Shape);
        if (_time is not { } t) return;

        var second = (dark ? _accentByNight : _accentByDay) ?? look.Second;
        var minutes = _seconds ? t.Minute + t.Second / 60.0 : t.Minute + Glide(t);
        double hourAngle = (t.Hour % 12 + minutes / 60) * 30, minuteAngle = minutes * 6;
        // Placed once a minute, for the middle of that minute, so that it never creeps along with the seconds.
        var placedFor = _seconds ? t.Minute + 0.5 : t.Minute;
        var place = Polar(SymbolAngle((t.Hour % 12 + placedFor / 60) * 30, Clearance(_design.HourHand),
            placedFor * 6, Clearance(_design.MinuteHand)), SymbolCenter.Y) - SymbolCenter;
        using (context.PushTransform(Matrix.CreateTranslation(place.X, place.Y)))
        {
            if (night) context.DrawGeometry(look.Symbol, null, Moon);
            else context.DrawEllipse(look.Symbol, null, SymbolCenter, SymbolRadius, SymbolRadius);
        }
        Turn(hourAngle, _design.HourHand, look.Ink);
        Turn(minuteAngle, _design.MinuteHand, look.Ink);
        if (_seconds) Turn(t.Second * 6, _design.SecondHand, second);
        context.DrawEllipse(_seconds ? second : look.Ink, null, Center, 0.08, 0.08);
        context.DrawEllipse(look.Face, null, Center, 0.028, 0.028);

        void Turn(double degrees, Geometry hand, IImmutableBrush brush)
        {
            using var turn = context.PushTransform(Rotation(degrees));
            context.DrawGeometry(brush, null, hand);
        }
    }

    /// <summary>How many degrees the sun or moon must keep from the middle of a hand, given the hand's widest part.</summary>
    private static double Clearance(Geometry hand)
    {
        const double gap = 0.045; // the moon is a little wider than the sun, and the minute hand moves within a minute
        return Math.Asin(Math.Min(1, (hand.Bounds.Width / 2 + SymbolRadius + gap) / SymbolCenter.Y)) * 180 / Math.PI;
    }

    /// <summary>
    /// Where the sun or moon goes, in degrees clockwise from 12: at 6 o'clock, or as near to it as the
    /// hour and minute hands allow. The second hand is ignored, because it has moved on a moment later.
    /// </summary>
    internal static double SymbolAngle(double hour, double hourClearance, double minute, double minuteClearance)
    {
        const double home = 180;
        double[] places = [home, hour - hourClearance, hour + hourClearance, minute - minuteClearance, minute + minuteClearance];
        return places.Where(p => IsClear(p, hour, hourClearance) && IsClear(p, minute, minuteClearance))
            .MinBy(p => Apart(p, home));

        static bool IsClear(double place, double hand, double clearance) => Apart(place, hand) >= clearance - 1e-6;

        static double Apart(double a, double b) => Math.Abs(Math.IEEERemainder(a - b, 360));
    }

    // ---- Styles. Each is built the first time a clock uses it, then shared by every clock that does.

    private sealed record Look(IImmutableBrush Face, IImmutableBrush Ink, IImmutableBrush Mark,
        IImmutableBrush Symbol, IImmutableBrush Second, IPen Rim)
    {
        /// <summary>A gradient for the dial. Null fills it with <see cref="Face"/>.</summary>
        public IImmutableBrush? Dial { get; init; }

        public static Look Create(string face, string rim, string ink, string mark, string symbol, string second) =>
            new(Brush(face), Brush(ink), Brush(mark), Brush(symbol), Brush(second), new ImmutablePen(Brush(rim), 0.03));
    }

    private sealed record Design(Look Day, Look Night, Geometry HourMarks, Geometry? MinuteMarks,
        Geometry HourHand, Geometry MinuteHand, Geometry SecondHand)
    {
        /// <summary>Signs of age beneath the marks.</summary>
        public Wear[] Wear { get; init; } = [];
        /// <summary>Damage to the marks themselves, still beneath the hands.</summary>
        public Wear[] Chips { get; init; } = [];
    }

    /// <summary>One colour of wear, as a single shape so that it costs one draw call.</summary>
    private sealed record Wear(Geometry Shape, IImmutableBrush Day, IImmutableBrush Night)
    {
        public Wear(Geometry shape, string day, string night) : this(shape, Brush(day), Brush(night)) { }
    }

    private static Design DesignFor(FaceStyle style)
    {
        if (!Enum.IsDefined(style)) style = FaceStyle.Classic;
        return Designs[(int)style] ??= style switch
        {
            FaceStyle.Minimal => Minimal(),
            FaceStyle.Numerals => Numerals(),
            FaceStyle.Roman => Roman(),
            FaceStyle.Railway => Railway(),
            FaceStyle.Vintage => Vintage(),
            FaceStyle.Antique => Antique(),
            FaceStyle.Scratched => Scratched(),
            FaceStyle.Patina => Patina(),
            _ => Classic(),
        };
    }

    private static Look ClassicDay => Look.Create("#FBF8F0", "#A9A48F", "#232B4A", "#8C8A85", "#E09A1A", "#D0402B");
    private static Look ClassicNight => Look.Create("#2C3768", "#7684C4", "#F3F5FC", "#8E9ACB", "#FFC861", "#FF8A70");

    private static Design Classic() => new(ClassicDay, ClassicNight,
        Shape(s =>
        {
            // A double mark shows which way is up.
            s.Bar(0, 0.74, 0.92, 0.04, -0.045);
            s.Bar(0, 0.74, 0.92, 0.04, 0.045);
            for (var h = 1; h < 12; h++) s.Bar(h * 30, h % 3 == 0 ? 0.74 : 0.81, 0.92, 0.04);
        }),
        MinuteMarks(0.88, 0.92, 0.016),
        Hand(0, 0.52, 0.13, 0.10), Hand(0, 0.80, 0.085, 0.055), Hand(0.24, 0.86, 0.030, 0.018));

    /// <summary>No marks except one at 12, with slim hands.</summary>
    private static Design Minimal() => new(
        Look.Create("#E6EAF4", "#9AA5C0", "#2B3350", "#2B3350", "#D98E0B", "#C43A4B"),
        Look.Create("#272D42", "#66708F", "#E6EAF4", "#E6EAF4", "#FFC861", "#FF8C96"),
        Shape(s => s.Bar(0, 0.76, 0.88, 0.05)), null,
        Hand(0, 0.50, 0.07, 0.07), Hand(0, 0.78, 0.05, 0.05), Hand(0, 0.84, 0.018, 0.018));

    private static Design Numerals() => new(ClassicDay, ClassicNight,
        Digits(), MinuteMarks(0.91, 0.95, 0.016),
        Hand(0, 0.42, 0.12, 0.09), Hand(0, 0.66, 0.08, 0.05), Hand(0.2, 0.70, 0.030, 0.018));

    /// <summary>Roman numerals with their feet towards the centre, and leaf-shaped hands.</summary>
    private static Design Roman() => new(
        Look.Create("#F4E7CC", "#A98B5B", "#3B2717", "#A98B5B", "#CC7A12", "#A8321F"),
        Look.Create("#3A2740", "#9B7BA3", "#F6EBDD", "#9B7BA3", "#FFC861", "#FF9379"),
        Shape(s =>
        {
            for (var h = 0; h < 12; h++) s.Numeral(h * 30, RomanNumerals[h], 0.66, 0.90);
        }), null,
        Leaf(0.46, 0.15), Leaf(0.64, 0.10), Hand(0.2, 0.68, 0.030, 0.018));

    /// <summary>Heavy blocks and straight, square-ended hands that can be read from across a room.</summary>
    private static Design Railway() => new(
        Look.Create("#FFFFFF", "#8A8F9C", "#14161C", "#14161C", "#E09A1A", "#CF2E22"),
        Look.Create("#2B2E36", "#A4A9B5", "#FFFFFF", "#FFFFFF", "#FFC861", "#FF7F6B"),
        Shape(s =>
        {
            for (var h = 0; h < 12; h++) s.Bar(h * 30, h % 3 == 0 ? 0.62 : 0.72, 0.92, h % 3 == 0 ? 0.13 : 0.085);
        }), null,
        Shape(s => s.Bar(0, -0.16, 0.54, 0.15)), Shape(s => s.Bar(0, -0.16, 0.84, 0.10)),
        Shape(s => s.Bar(0, -0.24, 0.80, 0.04)));

    // ---- Aged styles. The wear is random but seeded, so it is the same every time.

    /// <summary>A mid-century dial: yellowed cream by day, sun-browned black by night, with stains and age spots.</summary>
    private static Design Vintage() => new(
        Look.Create("#EBD7A0", "#8A6A3A", "#3A2413", "#6E5230", "#B4511A", "#9C2A1A") with
            { Dial = Radial("#F5E8C0", "#EAD49A", "#B58A48") },
        Look.Create("#402D1F", "#8A6A45", "#F0DFB2", "#B79B6C", "#FFC861", "#FF8E66") with
            { Dial = Radial("#513A28", "#3E2B1D", "#1C120B") },
        Shape(s =>
        {
            s.Digits("12", 0, -0.74);
            s.Digits("3", 0.76, 0);
            s.Digits("6", 0, 0.74);
            s.Digits("9", -0.76, 0);
            for (var h = 1; h < 12; h++)
                if (h % 3 != 0) s.Wedge(h * 30, 0.64, 0.86, 0.02, 0.065);
        }),
        Shape(s =>
        {
            for (var i = 0; i < 60; i++) s.Dot(Polar(i * 6, 0.925), i % 5 == 0 ? 0.014 : 0.008);
        }),
        Dauphine(0.50, 0.17), Dauphine(0.80, 0.115), Hand(0.24, 0.84, 0.026, 0.016))
    {
        Wear =
        [
            new(Shape(s =>
            {
                var random = new Random(1957);
                foreach (var (angle, distance, size) in new[] { (40, 0.78, 0.30), (75, 0.86, 0.2), (205, 0.74, 0.34), (248, 0.88, 0.18), (320, 0.85, 0.22) })
                    s.Blob(Polar(angle, distance), size, 0.35, random);
            }), "#2E8A5A1E", "#30A87B4A"),
            new(Shape(s =>
            {
                // The tide marks left by two drops of water.
                var random = new Random(12);
                s.Loop(new Point(-0.34, 0.36), 0.36, 0.014, random);
                s.Loop(new Point(0.46, -0.38), 0.25, 0.012, random);
            }), "#668A5A1E", "#50C79A62"),
            new(Shape(s =>
            {
                var random = new Random(7);
                for (var i = 0; i < 70; i++)
                    s.Blob(Scatter(random, 0.2, 0.93), 0.006 + 0.026 * Math.Pow(random.NextDouble(), 3), 0.3, random);
            }), "#8C7A4716", "#80140B05"),
        ],
    };

    /// <summary>A pocket watch: cracked enamel in a brass case, with a minute track and ringed hands.</summary>
    private static Design Antique() => new(
        Look.Create("#FAF5E6", "#A37C35", "#1F2F5E", "#5B5548", "#C9821A", "#A8321F") with
            { Dial = Radial("#FFFCF2", "#F8F1DD", "#DCCFAE") },
        Look.Create("#22201F", "#B08A42", "#EBD08C", "#A98F5C", "#FFDF9A", "#FF8A70") with
            { Dial = Radial("#302D2B", "#232120", "#121110") },
        Shape(s =>
        {
            for (var h = 0; h < 12; h++)
            {
                s.Numeral(h * 30, RomanNumerals[h], 0.62, 0.82, 0.72);
                s.Bar(h * 30, 0.87, 0.94, 0.04);
            }
            s.Loop(Center, 0.87, 0.012);
            s.Loop(Center, 0.94, 0.012);
        }),
        MinuteMarks(0.87, 0.94, 0.013),
        Ringed(0.53, 0.33, 0.075, 0.07), Ringed(0.84, 0.48, 0.06, 0.055), Hand(0.24, 0.86, 0.024, 0.014))
    {
        Wear =
        [
            new(Shape(s =>
            {
                var random = new Random(1880);
                s.Blob(Polar(128, 0.72), 0.30, 0.4, random);
                s.Blob(Polar(300, 0.80), 0.24, 0.4, random);
                s.Blob(Polar(20, 0.88), 0.14, 0.4, random);
            }), "#22A07A2C", "#246E5A3A"),
            new(Shape(s =>
            {
                // Each crack starts at the edge and stops well short of the centre, so it cannot pass for a hand.
                var random = new Random(1893);
                s.Crack(118, 0.96, 205, 0.80, random);
                s.Crack(146, 0.96, 60, 0.55, random);
                s.Crack(292, 0.96, 150, 0.75, random);
                s.Crack(318, 0.96, 235, 0.50, random);
                s.Crack(22, 0.96, 100, 0.45, random);
            }), "#B86E5C3C", "#B08F8168"),
        ],
        Chips =
        [
            // Enamel broken away at the edge, down to the metal.
            new(Shape(s =>
            {
                var random = new Random(4);
                s.Blob(Polar(132, 0.93), 0.115, 0.4, random);
                s.Blob(Polar(305, 0.95), 0.075, 0.4, random);
            }), "#C9BA94", "#57504A"),
            new(Shape(s =>
            {
                var random = new Random(4);
                s.Blob(Polar(132, 0.95), 0.085, 0.4, random);
                s.Blob(Polar(305, 0.965), 0.05, 0.4, random);
            }), "#7A6E5C", "#8C7B5E"),
        ],
    };

    /// <summary>A steel tool watch that has been knocked about: scuffs, scratches and flaking paint.</summary>
    private static Design Scratched() => new(
        Look.Create("#C6CACE", "#7B8087", "#17191D", "#3B3F45", "#B86A00", "#B3261A") with
            { Dial = Sheen("#DDE0E3", "#B4B9BE", "#D3D7DA", "#A9AEB4") },
        Look.Create("#30343A", "#868C94", "#E6EDD6", "#9AA1A0", "#FFC861", "#FF8352") with
            { Dial = Sheen("#41464D", "#272B30", "#383D43", "#1F2226") },
        Shape(s =>
        {
            s.Wedge(0, 0.62, 0.90, 0, 0.24);
            for (var h = 1; h < 12; h++) s.Bar(h * 30, h % 3 == 0 ? 0.64 : 0.72, 0.90, h % 3 == 0 ? 0.10 : 0.07);
        }),
        MinuteMarks(0.86, 0.92, 0.016),
        Sword(0.52, 0.075, 0.15), Sword(0.82, 0.055, 0.105), Hand(0.24, 0.86, 0.030, 0.018))
    {
        Wear =
        [
            new(Shape(s =>
            {
                var random = new Random(31);
                s.Scuff(Polar(60, 0.55), 0.34, 25, 26, random);
                s.Scuff(Polar(215, 0.60), 0.38, -40, 30, random);
                s.Scuff(Polar(330, 0.62), 0.26, 70, 18, random);
            }), "#A8FFFFFF", "#48D5DCE4"),
            new(Shape(s => s.Scratches(new Random(8), 34, 0.007)), "#78303640", "#90070809"),
        ],
        Chips =
        [
            new(Shape(s =>
            {
                // Paint flaked off the edges of the markers.
                var random = new Random(77);
                for (var i = 0; i < 30; i++)
                    s.Blob(Polar(random.Next(12) * 30 + random.Next(-5, 6), 0.63 + random.NextDouble() * 0.28),
                        0.012 + 0.02 * random.NextDouble(), 0.5, random);
            }), "#C2C6CA", "#31353A"),
            new(Shape(s =>
            {
                // Gouges deep enough to cut through the markers: a dark groove, then its bright lip below.
                s.Gouge(0);
            }), "#B0343A42", "#D0050607"),
            new(Shape(s => s.Gouge(0.014)), "#E8FFFFFF", "#909AA3AD"),
        ],
    };

    /// <summary>Copper by day and dark bronze by night, with green oxidation creeping in from the edge.</summary>
    private static Design Patina() => new(
        Look.Create("#EDC09B", "#5E8F7E", "#26130A", "#26130A", "#A8430F", "#8E1B12") with
            { Dial = Radial("#F8D6B6", "#EBBB94", "#A5653D") },
        Look.Create("#3A271C", "#4F8878", "#F6E8CF", "#F6E8CF", "#FFC861", "#FF9272") with
            { Dial = Radial("#4B3325", "#37241A", "#1D120C") },
        Shape(s =>
        {
            // Studs, with a pair at 12.
            s.Dot(new Point(-0.075, -0.80), 0.06);
            s.Dot(new Point(0.075, -0.80), 0.06);
            for (var h = 1; h < 12; h++) s.Dot(Polar(h * 30, 0.80), h % 3 == 0 ? 0.07 : 0.045);
        }), null,
        Pointed(0.52, 0.125), Pointed(0.82, 0.085), Hand(0.24, 0.86, 0.030, 0.018))
    {
        Wear =
        [
            new(Oxide(grow: 0.05, specks: 0), "#70613A22", "#80100A06"), // tarnish around the green
            new(Oxide(grow: 0, specks: 40), "#E06FB39B", "#E02F6A5D"),
            new(Oxide(grow: -0.065, specks: 0), "#B0A5D6C2", "#A04C8F7E"), // the thickest crust is palest
            new(Shape(s =>
            {
                var random = new Random(91);
                for (var i = 0; i < 45; i++)
                    s.Blob(Scatter(random, 0.25, 0.94), 0.005 + 0.012 * random.NextDouble(), 0.4, random);
            }), "#80562E18", "#90150C07"),
        ],
        Chips =
        [
            new(Shape(s =>
            {
                var random = new Random(15);
                for (var i = 0; i < 22; i++)
                    s.Blob(Polar(random.Next(12) * 30 + random.Next(-4, 5), 0.75 + random.NextDouble() * 0.12),
                        0.008 + 0.016 * random.NextDouble(), 0.4, random);
            }), "#6FB39B", "#4C8F7E"),
        ],
    };

    private static StreamGeometry Oxide(double grow, int specks) => Shape(s =>
    {
        var random = new Random(1886);
        foreach (var (angle, distance, size) in new[]
                 {
                     (18, 0.90, 0.15), (48, 0.86, 0.24), (74, 0.93, 0.13), (112, 0.95, 0.12), (150, 0.88, 0.16),
                     (196, 0.90, 0.17), (222, 0.80, 0.30), (252, 0.88, 0.20), (285, 0.95, 0.10), (322, 0.90, 0.19),
                     (232, 0.46, 0.09), (52, 0.55, 0.08),
                 })
            s.Blob(Polar(angle, distance), Math.Max(0.02, size + grow), 0.45, random);
        for (var i = 0; i < specks; i++)
            s.Blob(Scatter(random, 0.5, 0.95), 0.008 + 0.022 * random.NextDouble(), 0.4, random);
    });

    // ---- Shapes. All point to 12, with "up" as negative Y.

    private static readonly string[] RomanNumerals =
        ["XII", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI"];

    /// <summary>A point at a clock angle (0 is 12, 90 is 3) and a distance from the centre.</summary>
    private static Point Polar(double degrees, double distance)
    {
        var a = degrees * Math.PI / 180;
        return new Point(Math.Sin(a) * distance, -Math.Cos(a) * distance);
    }

    /// <summary>A random point, spread evenly over the area between two distances from the centre.</summary>
    private static Point Scatter(Random random, double from, double to) =>
        Polar(random.NextDouble() * 360, Math.Sqrt(from * from + random.NextDouble() * (to * to - from * from)));

    private static Matrix Rotation(double degrees) => Matrix.CreateRotation(degrees * Math.PI / 180);

    private static StreamGeometry Shape(Action<Pencil> draw)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        g.SetFillRule(FillRule.NonZero); // overlapping strokes stay solid
        draw(new Pencil(g));
        return geometry;
    }

    private static StreamGeometry MinuteMarks(double from, double to, double width) => Shape(s =>
    {
        for (var i = 0; i < 60; i++)
            if (i % 5 != 0) s.Bar(i * 6, from, to, width);
    });

    /// <summary>A tapered hand with a round tip.</summary>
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

    /// <summary>A hand that swells in the middle and ends in a point.</summary>
    private static StreamGeometry Leaf(double tip, double width)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        g.BeginFigure(new Point(-0.02, 0), true);
        g.CubicBezierTo(new Point(-width * 0.75, -tip * 0.4), new Point(-width * 0.55, -tip * 0.7), new Point(0, -tip));
        g.CubicBezierTo(new Point(width * 0.55, -tip * 0.7), new Point(width * 0.75, -tip * 0.4), new Point(0.02, 0));
        g.EndFigure(true);
        return geometry;
    }

    /// <summary>A faceted lozenge, widest near the centre.</summary>
    private static StreamGeometry Dauphine(double tip, double width) => Shape(s => s.Polygon(
        new(0, 0.10), new(-width / 2, -0.08), new(0, -tip), new(width / 2, -0.08)));

    /// <summary>A blade that widens towards its point.</summary>
    private static StreamGeometry Sword(double tip, double baseWidth, double width) => Shape(s => s.Polygon(
        new(-baseWidth / 2, 0), new(-width / 2, -tip * 0.78), new(0, -tip), new(width / 2, -tip * 0.78), new(baseWidth / 2, 0)));

    private static StreamGeometry Pointed(double tip, double width) => Shape(s => s.Polygon(
        new(-width / 2, 0), new(-width / 2, -tip + width), new(0, -tip), new(width / 2, -tip + width), new(width / 2, 0)));

    /// <summary>A slim hand with an open ring before its tip.</summary>
    private static StreamGeometry Ringed(double tip, double ringAt, double ring, double width) => Shape(s =>
    {
        s.Polygon(new(-width * 0.7, 0), new(-width / 2, -ringAt + ring), new(width / 2, -ringAt + ring), new(width * 0.7, 0));
        s.Loop(new Point(0, -ringAt), ring, width * 0.7);
        s.Polygon(new(-width * 0.75, -ringAt - ring), new(0, -tip), new(width * 0.75, -ringAt - ring));
    });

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

    /// <summary>1 to 12 as outlines of the app's own font, so no other font is loaded.</summary>
    private static GeometryGroup Digits()
    {
        const double em = 100, size = 0.25, radius = 0.745;
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);
        var group = new GeometryGroup { FillRule = FillRule.NonZero };
        for (var h = 1; h <= 12; h++)
        {
            // The brush is never seen, but without one the outline comes back empty.
            var text = new FormattedText(h.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, typeface, em, Brushes.Black);
            if (text.BuildGeometry(default) is not { } outline) continue;
            var angle = h * Math.PI / 6;
            var middle = outline.Bounds.Center;
            outline.Transform = new MatrixTransform(Matrix.CreateTranslation(-middle.X, -middle.Y)
                * Matrix.CreateScale(size / em, size / em)
                * Matrix.CreateTranslation(Math.Sin(angle) * radius, -Math.Cos(angle) * radius));
            group.Children.Add(outline);
        }
        return group;
    }

    /// <summary>Adds straight-edged pieces to a shape, turned to their place on the face.</summary>
    private sealed class Pencil(StreamGeometryContext g)
    {
        public void Bar(double degrees, double from, double to, double width, double x = 0) =>
            Stroke(Rotation(degrees), x, x, from, to, width);

        /// <summary>A Roman numeral with its feet towards the centre, and a serif line along top and bottom.</summary>
        public void Numeral(double degrees, string numeral, double from, double to, double narrow = 1)
        {
            // narrow < 1 squeezes the numeral sideways so wide ones (VIII) don't touch their neighbours.
            double thick = 0.042 * narrow, thin = 0.022 * narrow, gap = 0.028 * narrow, serif = 0.02;
            var turn = Rotation(degrees);
            var width = numeral.Sum(Advance) - gap;
            var x = -width / 2;
            foreach (var c in numeral)
            {
                var w = Advance(c) - gap;
                double left = x + thick / 2, right = x + w - thick / 2, middle = x + w / 2;
                if (c == 'I') Stroke(turn, middle, middle, from, to, thick);
                else if (c == 'V')
                {
                    Stroke(turn, middle, left, from, to, thick);
                    Stroke(turn, middle, right, from, to, thin);
                }
                else
                {
                    Stroke(turn, right, left, from, to, thick);
                    Stroke(turn, left, right, from, to, thin);
                }
                x += w + gap;
            }
            Stroke(turn, 0, 0, from, from + serif, width + 0.03 * narrow);
            Stroke(turn, 0, 0, to - serif, to, width + 0.03 * narrow);

            double Advance(char c) => c == 'I' ? thick + gap : (0.135 + 0.028) * narrow;
        }

        /// <summary>A mark whose width changes from its inner to its outer end.</summary>
        public void Wedge(double degrees, double from, double to, double fromWidth, double toWidth)
        {
            var turn = Rotation(degrees);
            Polygon(new Point(-fromWidth / 2, -from).Transform(turn), new Point(-toWidth / 2, -to).Transform(turn),
                new Point(toWidth / 2, -to).Transform(turn), new Point(fromWidth / 2, -from).Transform(turn));
        }

        /// <summary>Corners must run clockwise on screen: overlapping shapes that run opposite ways cancel out.</summary>
        public void Polygon(params ReadOnlySpan<Point> corners)
        {
            g.BeginFigure(corners[0], true);
            foreach (var corner in corners[1..]) g.LineTo(corner);
            g.EndFigure(true);
        }

        public void Dot(Point at, double radius)
        {
            var size = new Size(radius, radius);
            g.BeginFigure(at.WithX(at.X - radius), true);
            g.ArcTo(at.WithX(at.X + radius), size, 0, false, SweepDirection.Clockwise);
            g.ArcTo(at.WithX(at.X - radius), size, 0, false, SweepDirection.Clockwise);
            g.EndFigure(true);
        }

        /// <summary>A line through the points. Its width changes evenly from start to end.</summary>
        public void Line(IReadOnlyList<Point> points, double startWidth, double endWidth)
        {
            var left = new Point[points.Count];
            var right = new Point[points.Count];
            for (var i = 0; i < points.Count; i++)
            {
                var along = points[Math.Min(i + 1, points.Count - 1)] - points[Math.Max(i - 1, 0)];
                var length = Math.Max(1e-9, Math.Sqrt(along.X * along.X + along.Y * along.Y));
                var half = (startWidth + (endWidth - startWidth) * i / (points.Count - 1)) / 2;
                var across = new Vector(along.Y / length * half, -along.X / length * half);
                left[i] = points[i] + across;
                right[points.Count - 1 - i] = points[i] - across;
            }
            g.BeginFigure(left[0], true);
            foreach (var p in left.AsSpan(1)) g.LineTo(p);
            foreach (var p in right) g.LineTo(p);
            g.EndFigure(true);
        }

        /// <summary>A circle drawn as a line; with <paramref name="random"/> it wobbles and varies in weight.</summary>
        public void Loop(Point center, double radius, double width, Random? random = null)
        {
            const int steps = 48;
            double a = random?.NextDouble() * 6 ?? 0, b = random?.NextDouble() * 6 ?? 0;
            var points = new Point[steps + 1];
            for (var i = 0; i <= steps; i++)
            {
                var turn = i * 2 * Math.PI / steps;
                var r = random is null ? radius : radius * (1 + 0.06 * Math.Sin(2 * turn + a) + 0.035 * Math.Sin(5 * turn + b));
                points[i] = Inside(center + new Vector(Math.Cos(turn) * r, Math.Sin(turn) * r));
            }
            Line(points, width, width);
        }

        /// <summary>A soft-cornered, uneven patch.</summary>
        public void Blob(Point center, double radius, double roughness, Random random)
        {
            var count = radius < 0.04 ? 6 : radius < 0.12 ? 11 : 20;
            var points = new Point[count];
            for (var i = 0; i < count; i++)
            {
                var turn = i * 2 * Math.PI / count;
                var r = radius * (1 - roughness * random.NextDouble());
                points[i] = Inside(center + new Vector(Math.Cos(turn) * r, Math.Sin(turn) * r));
            }
            g.BeginFigure(Middle(points[^1], points[0]), true);
            for (var i = 0; i < count; i++) g.QuadraticBezierTo(points[i], Middle(points[i], points[(i + 1) % count]));
            g.EndFigure(true);

            static Point Middle(Point a, Point b) => (a + b) / 2;
        }

        /// <summary>A hairline crack that wanders from the edge towards another point on the dial, with side branches.</summary>
        public void Crack(double fromDegrees, double from, double towardsDegrees, double towards, Random random)
        {
            Point start = Polar(fromDegrees, from), end = Polar(towardsDegrees, towards);
            Wander(start, end, 0.016, 2);

            void Wander(Point a, Point b, double width, int branches)
            {
                var d = b - a;
                var length = Math.Sqrt(d.X * d.X + d.Y * d.Y);
                var count = Math.Max(3, (int)(length / 0.07));
                var bend = (random.NextDouble() - 0.5) * 0.35;
                var points = new Point[count + 1];
                for (var i = 0; i <= count; i++)
                {
                    var t = (double)i / count;
                    var off = bend * Math.Sin(t * Math.PI) + (i == 0 ? 0 : (random.NextDouble() - 0.5) * 0.055 / length);
                    var p = a + d * t + new Vector(-d.Y, d.X) * off;
                    // Keep clear of the centre, where the hands meet.
                    var distance = Math.Sqrt(p.X * p.X + p.Y * p.Y);
                    points[i] = Inside(distance < 0.22 ? p * (0.22 / Math.Max(distance, 0.01)) : p);
                }
                Line(points, width, 0.003);
                for (var n = 0; n < branches; n++)
                {
                    var i = random.Next(1, count);
                    var side = random.Next(2) == 0 ? 0.8 : -0.8;
                    var branch = Matrix.CreateRotation(side + (random.NextDouble() - 0.5) * 0.5);
                    var reach = (0.18 + 0.2 * random.NextDouble()) / length;
                    Wander(points[i], points[i] + (Vector)new Point(d.X * reach, d.Y * reach).Transform(branch), width * 0.6, 0);
                }
            }
        }

        /// <summary>A rubbed patch of short, nearly parallel hairlines.</summary>
        public void Scuff(Point center, double size, double degrees, int count, Random random)
        {
            for (var i = 0; i < count; i++)
            {
                var a = (degrees + random.Next(-9, 10)) * Math.PI / 180;
                var half = new Vector(Math.Cos(a), Math.Sin(a)) * size * (0.15 + 0.35 * random.NextDouble());
                var at = center + new Vector((random.NextDouble() - 0.5) * size, (random.NextDouble() - 0.5) * size);
                Line([Inside(at - half), Inside(at), Inside(at + half)], 0.004, 0.010);
            }
        }

        /// <summary>Fine, slightly curved scratches in every direction, none of them through the centre.</summary>
        public void Scratches(Random random, int count, double width)
        {
            for (var i = 0; i < count; i++)
            {
                var at = Scatter(random, 0.3, 0.9);
                var a = random.NextDouble() * Math.PI;
                var half = new Vector(Math.Cos(a), Math.Sin(a)) * (0.05 + 0.2 * random.NextDouble());
                var bow = new Vector(-half.Y, half.X) * (random.NextDouble() - 0.5) * 0.3;
                Line([Inside(at - half), Inside(at + bow), Inside(at + half)], width, 0.002);
            }
        }

        public void Gouge(double below)
        {
            var down = new Vector(0, below);
            Line([new Point(0.30, -0.88) + down, new Point(0.52, -0.66) + down, new Point(0.83, -0.42) + down], 0.004, 0.020);
            Line([new Point(-0.90, 0.10) + down, new Point(-0.62, 0.30) + down, new Point(-0.40, 0.52) + down], 0.020, 0.004);
            Line([new Point(0.22, 0.80) + down, new Point(0.46, 0.66) + down, new Point(0.60, 0.62) + down], 0.004, 0.016);
        }

        /// <summary>Upright numbers in round, even strokes. Only the digits a quarter-hour needs: 1, 2, 3, 6 and 9.</summary>
        public void Digits(string digits, double x, double y)
        {
            const double height = 0.27, weight = 0.042;
            var width = digits.Sum(Width);
            var left = x - width / 2;
            foreach (var digit in digits)
            {
                var middle = left + Width(digit) / 2;
                foreach (var stroke in Strokes(digit))
                    Line(stroke.Select(p => new Point(middle + p.X * height, y + (p.Y - 0.5) * height)).ToArray(), weight, weight);
                left += Width(digit);
            }

            static double Width(char c) => c == '1' ? 0.13 : 0.21;

            static IEnumerable<IEnumerable<Point>> Strokes(char c) => c switch
            {
                '1' => [[new(-0.17, 0.2), new(0.07, 0.02)], [new(0.07, 0), new(0.07, 1)]],
                '2' => [[.. Arc(0, 0.28, 0.28, 185, 395), new(-0.27, 0.95)], [new(-0.32, 0.94), new(0.32, 0.94)]],
                '3' => [Arc(0, 0.23, 0.23, 200, 450), Arc(0, 0.73, 0.27, -90, 160)],
                '6' => Six,
                _ => Six.Select(stroke => stroke.Select(p => new Point(-p.X, 1 - p.Y))),
            };

            static IEnumerable<Point> Arc(double x, double y, double r, double from, double to) =>
                Enumerable.Range(0, 17).Select(i => (from + (to - from) * i / 16) * Math.PI / 180)
                    .Select(a => new Point(x + Math.Cos(a) * r, y + Math.Sin(a) * r));
        }

        private static IEnumerable<Point>[] Six =>
        [
            Enumerable.Range(0, 25).Select(i => i * Math.PI / 12).Select(a => new Point(Math.Cos(a) * 0.29, 0.71 + Math.Sin(a) * 0.29)),
            Enumerable.Range(0, 9).Select(i => i / 8.0).Select(t =>
                new Point(-0.29 * (1 - t * t) + 0.16 * t * t, 0.71 * (1 - t) * (1 - t) + 0.44 * t * (1 - t))),
        ];

        /// <summary>Pulls a point back onto the dial, so wear never spills over the edge.</summary>
        private static Point Inside(Point p)
        {
            var distance = Math.Sqrt(p.X * p.X + p.Y * p.Y);
            return distance > 0.97 ? p * (0.97 / distance) : p;
        }

        /// <summary>A stroke from one distance from the centre to another, slanting if the two X values differ.</summary>
        private void Stroke(Matrix turn, double fromX, double toX, double from, double to, double width)
        {
            g.BeginFigure(new Point(fromX - width / 2, -from).Transform(turn), true);
            g.LineTo(new Point(toX - width / 2, -to).Transform(turn));
            g.LineTo(new Point(toX + width / 2, -to).Transform(turn));
            g.LineTo(new Point(fromX + width / 2, -from).Transform(turn));
            g.EndFigure(true);
        }
    }

    private static ImmutableSolidColorBrush Brush(string hex) => new(Color.Parse(hex));

    /// <summary>A dial that darkens towards its edge.</summary>
    private static ImmutableRadialGradientBrush Radial(string middle, string body, string edge) =>
        new([new(0, Color.Parse(middle)), new(0.68, Color.Parse(body)), new(1, Color.Parse(edge))],
            radiusX: RelativeScalar.Middle, radiusY: RelativeScalar.Middle);

    /// <summary>Bands of light across metal, from top left to bottom right.</summary>
    private static ImmutableLinearGradientBrush Sheen(params string[] colors) =>
        new([.. colors.Select((c, i) => new ImmutableGradientStop(i / (colors.Length - 1.0), Color.Parse(c)))],
            startPoint: new RelativePoint(0.1, 0, RelativeUnit.Relative), endPoint: new RelativePoint(0.9, 1, RelativeUnit.Relative));
}
