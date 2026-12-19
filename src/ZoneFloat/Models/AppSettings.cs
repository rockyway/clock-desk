using System.Text.Json.Serialization;

namespace ZoneFloat.Models;

internal enum DisplayMode { Digital, Analog }
internal enum ThemeChoice { System, Light, Dark }
internal enum LayoutChoice { Horizontal, Vertical }
internal enum FaceStyle { Classic, Minimal, Numerals, Roman, Railway, Vintage, Antique, Scratched, Patina }

internal sealed class ClockConfig
{
    /// <summary>Follows the computer's own time zone, even when that changes.</summary>
    public const string LocalZone = "local";

    public string Label { get; set; } = "";
    public string City { get; set; } = "";
    public string TimeZoneId { get; set; } = LocalZone;

    /// <summary>The name of a ClockColor, or null for the theme's own text colour.</summary>
    public string? Color { get; set; }
    public FaceStyle Face { get; set; } = FaceStyle.Classic;

    /// <summary>Where the user is. The other clocks count their day and hours from it. At most one is set.</summary>
    public bool IsMain { get; set; }
}

internal sealed class AppSettings
{
    public const double MinFontSize = 14, MaxFontSize = 100, MinOpacity = 0.2;

    public List<ClockConfig> Clocks { get; set; } = [];
    public DisplayMode Mode { get; set; } = DisplayMode.Digital;
    public LayoutChoice Layout { get; set; } = LayoutChoice.Horizontal;
    public ThemeChoice Theme { get; set; } = ThemeChoice.Dark;
    public string FontFamily { get; set; } = "Cascadia Mono";
    public double FontSize { get; set; } = 26;
    public double Opacity { get; set; } = 1;

    /// <summary>Ignores <see cref="Opacity"/> while only the desktop is behind the widget.</summary>
    public bool SolidOverDesktop { get; set; } = true;

    /// <summary>The panel behind the clocks only, from 0 (none) to 1. The clocks themselves stay solid.</summary>
    public double BackgroundOpacity { get; set; } = 1;
    public bool Use24Hour { get; set; } = true;
    public bool ShowSeconds { get; set; } = true;
    public bool ShowDate { get; set; } = true;
    public bool ShowOffset { get; set; } = true;

    /// <summary>Puts the offset after the city, as in "Saigon (UTC+7)", instead of on its own line.</summary>
    public bool OffsetByCity { get; set; }
    public bool ShowTimeUnderAnalog { get; set; } = true;

    /// <summary>Analog clocks show nothing but the face and the city name, whatever the other Show options say.</summary>
    public bool FaceAndCityOnly { get; set; }
    public bool Compact { get; set; }

    /// <summary>Shows the title bar only while the mouse is over the widget.</summary>
    public bool AutoHideTitleBar { get; set; } = true;
    public bool AlwaysOnTop { get; set; } = true;
    public bool CloseToTray { get; set; } = true;
    public bool AutoUpdate { get; set; } = true;

    /// <summary>Plays a melody and strikes the hour, on the hour.</summary>
    public bool Chime { get; set; }
    public double ChimeVolume { get; set; } = 0.5;

    /// <summary>Also plays the shorter Westminster melody at a quarter past, half past and a quarter to. Needs <see cref="Chime"/>.</summary>
    public bool ChimeQuarters { get; set; }

    /// <summary>No chime from <see cref="QuietFrom"/> up to, but not including, <see cref="QuietUntil"/>.</summary>
    public bool QuietHours { get; set; } = true;
    public int QuietFrom { get; set; } = 22;
    public int QuietUntil { get; set; } = 7;

    /// <summary>Where the user last dropped the widget, in physical pixels. Null until it is first moved.</summary>
    public int? X { get; set; }
    public int? Y { get; set; }

    public static AppSettings CreateDefault() =>
        new() { Clocks = [new ClockConfig { Label = "Local", City = "This computer" }] };

    /// <param name="clock">Null leaves no main clock, so the computer's own time is the reference.</param>
    public void SetMain(ClockConfig? clock)
    {
        foreach (var c in Clocks) c.IsMain = c == clock;
    }

    /// <summary>Repairs values that parsed but make no sense, e.g. after a hand edit.</summary>
    public AppSettings Normalize()
    {
        Clocks = (Clocks ?? []).Where(c => c is not null).ToList();
        foreach (var c in Clocks)
        {
            c.Label ??= "";
            c.City ??= "";
            c.TimeZoneId ??= "";
            if (!Enum.IsDefined(c.Face)) c.Face = FaceStyle.Classic;
        }
        SetMain(Clocks.Find(c => c.IsMain));
        if (string.IsNullOrWhiteSpace(FontFamily)) FontFamily = "Cascadia Mono";
        FontSize = Math.Clamp(FontSize, MinFontSize, MaxFontSize);
        Opacity = Math.Clamp(Opacity, MinOpacity, 1);
        BackgroundOpacity = Math.Clamp(BackgroundOpacity, 0, 1);
        ChimeVolume = Math.Clamp(ChimeVolume, 0, 1);
        QuietFrom = Math.Clamp(QuietFrom, 0, 23);
        QuietUntil = Math.Clamp(QuietUntil, 0, 23);
        if (!Enum.IsDefined(Mode)) Mode = DisplayMode.Digital;
        if (!Enum.IsDefined(Layout)) Layout = LayoutChoice.Horizontal;
        if (!Enum.IsDefined(Theme)) Theme = ThemeChoice.Dark;
        return this;
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJson : JsonSerializerContext;
