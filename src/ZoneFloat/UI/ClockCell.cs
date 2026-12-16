using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneFloat.Models;
using ZoneFloat.Services;

namespace ZoneFloat.UI;

internal sealed class ClockCell : Border
{
    private readonly AppSettings _settings;
    private readonly Palette _palette;
    private readonly TextBlock _time, _date;
    private readonly TextBlock? _offset, _dayNight;
    private readonly AnalogFace? _face;
    private TimeZoneInfo? _zone;

    public ClockConfig Config { get; }
    public TimeZoneInfo? Zone => _zone;

    public ClockCell(ClockConfig config, AppSettings settings, Palette palette)
    {
        Config = config;
        _settings = settings;
        _palette = palette;

        var color = ClockColor.Find(config.Color)?.Current;
        var mono = Ui.Mono(settings.FontFamily);
        var analog = settings.Mode == DisplayMode.Analog;
        var small = Math.Max(11, settings.FontSize * 0.44);
        var timeSize = analog ? Math.Max(12, settings.FontSize * 0.62) : settings.FontSize;
        var timeChars = ClockService.FormatTime(default, settings.Use24Hour, settings.ShowSeconds).Length;
        var faceSize = settings.FontSize * 4.4;
        // Monospaced glyphs are about 0.6 em wide. A fixed width keeps wrapped rows lined up
        // and stops the widget from resizing when "Wed" becomes "Tomorrow".
        Width = 22 + Math.Ceiling(Math.Max(timeChars * timeSize * 0.6,
            Math.Max((settings.ShowDate ? 17 : 9) * small * 0.6, analog ? faceSize : 0)));
        Padding = new Thickness(8, settings.Compact ? 3 : 6);
        Background = Brushes.Transparent; // makes the whole cell draggable and right-clickable

        var stack = new StackPanel { Spacing = 1 };
        Child = stack;
        if (analog)
        {
            _face = new AnalogFace(config.Face, color) { Width = faceSize, Height = faceSize, Margin = new Thickness(0, 0, 0, 5) };
            stack.Children.Add(_face);
        }
        var labelSize = Math.Max(12, small * 1.1);
        var label = Text(config.Label, FontFamily.Default, labelSize, palette.Text, FontWeight.SemiBold);
        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 5, HorizontalAlignment = HorizontalAlignment.Center,
        };
        if (config.IsMain)
        {
            Background = palette.Highlight;
            CornerRadius = new CornerRadius(6);
            header.Children.Add(Icon(Ui.Pin, labelSize, palette.Accent));
        }
        header.Children.Add(label);
        // The analog faces draw their own sun and moon.
        if (!analog) header.Children.Add(_dayNight = Icon("", labelSize, palette.Accent));
        label.MaxWidth = Width - 18 - (header.Children.Count - 1) * (labelSize + 5);
        stack.Children.Add(header);
        // With digital time turned off, an analog clock still says AM or PM.
        _time = analog && !settings.ShowTimeUnderAnalog
            ? Text("", mono, small, color ?? palette.Muted)
            : Text("", mono, timeSize, color ?? palette.Text);
        stack.Children.Add(_time);
        if (settings.ShowOffset) stack.Children.Add(_offset = Text("", mono, small, palette.Muted));
        stack.Children.Add(_date = Text("", mono, small, palette.Muted));
        ResolveZone();
    }

    public void ResolveZone() => _zone = ClockService.FindZone(Config.TimeZoneId);

    /// <param name="main">The clock the others are compared with, or null for the computer's time.</param>
    public void Update(DateTimeOffset utcNow, ClockCell? main)
    {
        if (_zone is null)
        {
            _face?.Update(null, false);
            _time.Text = "--:--";
            if (_offset is not null) _offset.Text = "Unknown zone";
            _date.Text = "Click to fix";
            _date.Foreground = _palette.Accent;
            SetTip($"“{Config.TimeZoneId}” is not a known time zone. Click to choose a city.");
            return;
        }

        var r = ClockService.Read(_zone, utcNow, main?.Zone);
        _face?.Update(r.Time, _settings.ShowSeconds);
        _time.Text = _face is null || _settings.ShowTimeUnderAnalog
            ? ClockService.FormatTime(r.Time, _settings.Use24Hour, _settings.ShowSeconds)
            : r.Time.Hour < 12 ? "AM" : "PM";
        if (_offset is not null) _offset.Text = ClockService.FormatOffset(r.Offset);
        if (_dayNight is not null)
        {
            _dayNight.Text = r.IsNight ? Ui.Moon : Ui.Sun;
            _dayNight.Foreground = r.IsNight ? _palette.Muted : _palette.Accent;
        }
        _date.Text = ClockService.FormatDate(r, _settings.ShowDate);
        _date.Foreground = r.DayDifference == 0 ? _palette.Muted : _palette.Accent;
        _date.IsVisible = _date.Text.Length > 0;
        var comparison = main == this
            ? "Your main clock"
            : $"{ClockService.DayWord(r.DayDifference)}. {ClockService.FormatDifference(r.Ahead, main?.Config.Label ?? "this computer")}";
        SetTip($"{Config.City}\n{(Config.TimeZoneId == ClockConfig.LocalZone ? _zone.Id : Config.TimeZoneId)}\n{(r.IsNight ? "Night" : "Day")}. {comparison}");
    }

    private void SetTip(string tip)
    {
        if (ToolTip.GetTip(this) as string != tip) ToolTip.SetTip(this, tip);
    }

    private static TextBlock Icon(string glyph, double size, IBrush brush)
    {
        var icon = Text(glyph, Ui.IconFont, size, brush);
        icon.VerticalAlignment = VerticalAlignment.Center;
        return icon;
    }

    private static TextBlock Text(string text, FontFamily font, double size, IBrush brush,
        FontWeight weight = FontWeight.Normal) => new()
    {
        Text = text,
        FontFamily = font,
        FontSize = size,
        FontWeight = weight,
        Foreground = brush,
        HorizontalAlignment = HorizontalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
    };
}
