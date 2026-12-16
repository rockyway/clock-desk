using System.Text.Json.Serialization;

namespace ZoneFloat.Models;

internal enum DisplayMode { Digital, Analog }
internal enum ThemeChoice { System, Light, Dark }
internal enum LayoutChoice { Horizontal, Vertical }

internal sealed class ClockConfig
{
    /// <summary>Follows the computer's own time zone, even when that changes.</summary>
    public const string LocalZone = "local";

    public string Label { get; set; } = "";
    public string City { get; set; } = "";
    public string TimeZoneId { get; set; } = LocalZone;
}

internal sealed class AppSettings
{
    public const double MinFontSize = 14, MaxFontSize = 60, MinOpacity = 0.2;

    public List<ClockConfig> Clocks { get; set; } = [];
    public DisplayMode Mode { get; set; } = DisplayMode.Digital;
    public LayoutChoice Layout { get; set; } = LayoutChoice.Horizontal;
    public ThemeChoice Theme { get; set; } = ThemeChoice.Dark;
    public string FontFamily { get; set; } = "Cascadia Mono";
    public double FontSize { get; set; } = 26;
    public double Opacity { get; set; } = 1;
    public bool Use24Hour { get; set; } = true;
    public bool ShowSeconds { get; set; } = true;
    public bool ShowDate { get; set; } = true;
    public bool ShowOffset { get; set; } = true;
    public bool ShowTimeUnderAnalog { get; set; } = true;
    public bool Compact { get; set; }
    public bool AlwaysOnTop { get; set; } = true;
    public bool CloseToTray { get; set; } = true;

    /// <summary>Where the user last dropped the widget, in physical pixels. Null until it is first moved.</summary>
    public int? X { get; set; }
    public int? Y { get; set; }

    public static AppSettings CreateDefault() =>
        new() { Clocks = [new ClockConfig { Label = "Local", City = "This computer" }] };

    /// <summary>Repairs values that parsed but make no sense, e.g. after a hand edit.</summary>
    public AppSettings Normalize()
    {
        Clocks = (Clocks ?? []).Where(c => c is not null).ToList();
        foreach (var c in Clocks)
        {
            c.Label ??= "";
            c.City ??= "";
            c.TimeZoneId ??= "";
        }
        if (string.IsNullOrWhiteSpace(FontFamily)) FontFamily = "Cascadia Mono";
        FontSize = Math.Clamp(FontSize, MinFontSize, MaxFontSize);
        Opacity = Math.Clamp(Opacity, MinOpacity, 1);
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
