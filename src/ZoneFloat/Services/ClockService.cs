using System.Globalization;
using ZoneFloat.Models;

namespace ZoneFloat.Services;

/// <param name="Ahead">How far the clock is ahead of the reference zone.</param>
/// <param name="DayDifference">-1 yesterday, 0 today, 1 tomorrow, relative to the reference zone's date.</param>
internal readonly record struct ClockReading(DateTime Time, TimeSpan Offset, TimeSpan Ahead, int DayDifference)
{
    /// <summary>A fixed 06:00 to 18:00 day, the same rule as the analog faces. It ignores real sunrise times.</summary>
    public bool IsNight => Time.Hour is < 6 or >= 18;
}

internal static class ClockService
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    /// <summary>Zones Windows has no mapping for, with one that keeps the same time today.</summary>
    private static readonly Dictionary<string, string> Equivalents = new()
    {
        ["Asia/Urumqi"] = "Asia/Dhaka", // UTC+6, no DST
        ["America/Ciudad_Juarez"] = "America/Denver", // follows US Mountain Time
        ["America/Coyhaique"] = "America/Punta_Arenas", // UTC-3 all year since 2025
    };

    private static readonly TimeSpan TestShift =
        ShiftTo(Environment.GetEnvironmentVariable("ZONEFLOAT_NOW"), DateTimeOffset.Now);

    /// <summary>The time every clock and the chime go by. Only a test copy with ZONEFLOAT_NOW set differs from the real time.</summary>
    public static DateTimeOffset UtcNow => DateTimeOffset.UtcNow + TestShift;

    /// <summary>How far to move the clock so that it starts at a time of day such as 14:59:50.</summary>
    internal static TimeSpan ShiftTo(string? time, DateTimeOffset now) =>
        TimeOnly.TryParse(time, Culture, out var start) ? start.ToTimeSpan() - now.TimeOfDay : TimeSpan.Zero;

    /// <returns>Null when Windows does not know the zone.</returns>
    public static TimeZoneInfo? FindZone(string id) =>
        id == ClockConfig.LocalZone ? TimeZoneInfo.Local
        : TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone
        : Equivalents.TryGetValue(id, out var same) && TimeZoneInfo.TryFindSystemTimeZoneById(same, out zone) ? zone
        : null;

    /// <param name="reference">The zone to compare with: the main clock's, or null for the computer's.</param>
    public static ClockReading Read(TimeZoneInfo zone, DateTimeOffset utcNow, TimeZoneInfo? reference = null)
    {
        var there = TimeZoneInfo.ConvertTime(utcNow, zone);
        var here = TimeZoneInfo.ConvertTime(utcNow, reference ?? TimeZoneInfo.Local);
        return new ClockReading(there.DateTime, there.Offset, there.Offset - here.Offset,
            (there.Date - here.Date).Days);
    }

    public static string FormatTime(DateTime time, bool use24Hour, bool seconds) =>
        time.ToString((use24Hour, seconds) switch
        {
            (true, true) => "HH:mm:ss",
            (true, false) => "HH:mm",
            (false, true) => "hh:mm:ss tt",
            (false, false) => "hh:mm tt",
        }, Culture);

    public static string FormatOffset(TimeSpan offset) =>
        $"UTC{(offset < TimeSpan.Zero ? '-' : '+')}{offset.Duration().ToString(@"hh\:mm", Culture)}";

    /// <summary>The offset without needless zeros: UTC+7, UTC-8, UTC+5:45.</summary>
    public static string FormatShortOffset(TimeSpan offset) =>
        $"UTC{(offset < TimeSpan.Zero ? '-' : '+')}{offset.Duration().ToString(offset.Minutes == 0 ? "%h" : @"h\:mm", Culture)}";

    public static string DayWord(int difference) => difference switch
    {
        0 => "Today",
        > 0 => "Tomorrow",
        _ => "Yesterday",
    };

    /// <summary>The weekday is swapped for "Tomorrow" or "Yesterday" when the date differs from the reference.</summary>
    public static string FormatDate(ClockReading r, bool showDate) =>
        !showDate ? (r.DayDifference == 0 ? "" : DayWord(r.DayDifference))
        : r.DayDifference == 0 ? r.Time.ToString("ddd, d MMM", Culture)
        : $"{DayWord(r.DayDifference)}, {r.Time.ToString("d MMM", Culture)}";

    public static string FormatDifference(TimeSpan ahead, string reference)
    {
        if (ahead == TimeSpan.Zero) return $"Same time as {reference}";
        var d = ahead.Duration();
        var text = d.Minutes == 0 ? $"{(int)d.TotalHours} h" : $"{(int)d.TotalHours} h {d.Minutes} min";
        return $"{text} {(ahead > TimeSpan.Zero ? "ahead of" : "behind")} {reference}";
    }
}
