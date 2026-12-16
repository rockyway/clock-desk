using System.Diagnostics;
using System.Globalization;
using Avalonia;
using ZoneFloat.Models;
using ZoneFloat.Services;
using ZoneFloat.UI;

namespace ZoneFloat.Tests;

public class ClockServiceTests
{
    private static ClockReading Read(string zone, string utc, string local = "Etc/UTC") =>
        ClockService.Read(ClockService.FindZone(zone)!,
            DateTimeOffset.Parse(utc + "Z", CultureInfo.InvariantCulture), ClockService.FindZone(local));

    [Theory]
    [InlineData("Europe/London", "2026-03-29T00:59:59", "00:59:59", "UTC+00:00")]
    [InlineData("Europe/London", "2026-03-29T01:00:00", "02:00:00", "UTC+01:00")]
    [InlineData("America/New_York", "2026-11-01T05:59:59", "01:59:59", "UTC-04:00")]
    [InlineData("America/New_York", "2026-11-01T06:00:00", "01:00:00", "UTC-05:00")]
    [InlineData("Asia/Kathmandu", "2026-07-15T12:00:00", "17:45:00", "UTC+05:45")]
    [InlineData("America/St_Johns", "2026-01-15T12:00:00", "08:30:00", "UTC-03:30")]
    public void Handles_dst_and_fractional_offsets(string zone, string utc, string time, string offset)
    {
        var r = Read(zone, utc);
        Assert.Equal(time, ClockService.FormatTime(r.Time, true, true));
        Assert.Equal(offset, ClockService.FormatOffset(r.Offset));
    }

    [Theory]
    [InlineData(420, "UTC+7")]
    [InlineData(-480, "UTC-8")]
    [InlineData(0, "UTC+0")]
    [InlineData(345, "UTC+5:45")]
    [InlineData(-210, "UTC-3:30")]
    [InlineData(840, "UTC+14")]
    public void Short_offset_has_no_needless_zeros(int minutes, string expected) =>
        Assert.Equal(expected, ClockService.FormatShortOffset(TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData("Asia/Tokyo", "America/New_York", 1, "Tomorrow, 16 Jul")]
    [InlineData("America/New_York", "Asia/Tokyo", -1, "Yesterday, 15 Jul")]
    [InlineData("Asia/Seoul", "Asia/Tokyo", 0, "Thu, 16 Jul")]
    public void Compares_the_day_with_the_computer(string zone, string local, int days, string text)
    {
        var r = Read(zone, "2026-07-15T20:00:00", local);
        Assert.Equal(days, r.DayDifference);
        Assert.Equal(text, ClockService.FormatDate(r, true));
    }

    [Fact]
    public void Day_difference_works_across_new_year() =>
        Assert.Equal(1, Read("Asia/Tokyo", "2026-12-31T20:00:00").DayDifference);

    [Fact]
    public void Twelve_hour_time_shows_noon_and_midnight()
    {
        Assert.Equal("12:05 AM", ClockService.FormatTime(new DateTime(2026, 1, 1, 0, 5, 0), false, false));
        Assert.Equal("12:05 PM", ClockService.FormatTime(new DateTime(2026, 1, 1, 12, 5, 0), false, false));
    }

    [Theory]
    [InlineData("2026-07-15T05:59:59", true)]
    [InlineData("2026-07-15T06:00:00", false)]
    [InlineData("2026-07-15T17:59:59", false)]
    [InlineData("2026-07-15T18:00:00", true)]
    public void Night_runs_from_18_to_06(string utc, bool night) => Assert.Equal(night, Read("Etc/UTC", utc).IsNight);

    [Fact]
    public void Difference_names_the_main_clock()
    {
        var r = Read("America/Chicago", "2026-12-16T03:00:00", "Asia/Ho_Chi_Minh");
        Assert.Equal("13 h behind Saigon", ClockService.FormatDifference(r.Ahead, "Saigon"));
        Assert.Equal(-1, r.DayDifference);
    }

    [Fact]
    public void Unknown_zone_is_null() => Assert.Null(ClockService.FindZone("Mars/Olympus"));
}

public class CitySearchTests
{
    private static readonly CitySearch Search = new();

    [Theory]
    [InlineData("singapore", "Asia/Singapore")]
    [InlineData("LOND", "Europe/London")]
    [InlineData("london, canada", "America/Toronto")]
    [InlineData("london kentucky", "America/New_York")]
    [InlineData("são paulo", "America/Sao_Paulo")]
    [InlineData("sao paulo", "America/Sao_Paulo")]
    [InlineData("đà nẵng", "Asia/Ho_Chi_Minh")]
    [InlineData("saigon", "Asia/Ho_Chi_Minh")]
    [InlineData("japan", "Asia/Tokyo")]
    [InlineData("uk", "Europe/London")]
    [InlineData("Europe/Paris", "Europe/Paris")]
    [InlineData("utc", "Etc/UTC")]
    public void First_result_is_the_expected_place(string query, string zone) =>
        Assert.Equal(zone, Search.Find(query)[0].TimeZoneId);

    [Theory]
    [InlineData("")]
    [InlineData(" , ")]
    [InlineData("zzzzqqq")]
    public void No_match_is_empty(string query) => Assert.Empty(Search.Find(query));

    [Fact]
    public void Every_city_has_a_zone_windows_knows()
    {
        Assert.True(Search.Cities.Count >= 30_000);
        var unknown = Search.Cities.Select(c => c.TimeZoneId).Distinct().Where(z => ClockService.FindZone(z) is null).ToList();
        Assert.Empty(unknown);
    }

    [Fact]
    public void Search_is_fast()
    {
        Search.Find("warm up");
        var watch = Stopwatch.StartNew();
        foreach (var q in new[] { "l", "lon", "london canada", "zzzz" }) Search.Find(q);
        Assert.True(watch.ElapsedMilliseconds < 400, $"4 searches took {watch.ElapsedMilliseconds} ms");
    }
}

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "zonefloat-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void Saved_settings_come_back()
    {
        var s = AppSettings.CreateDefault();
        s.Clocks.Add(new ClockConfig { Label = "HQ", City = "Tokyo, Japan", TimeZoneId = "Asia/Tokyo", Color = "Teal", Face = FaceStyle.Roman });
        (s.BackgroundOpacity, s.FaceAndCityOnly, s.SolidOverDesktop, s.OffsetByCity) = (0, true, false, true);
        (s.Mode, s.Layout, s.Theme, s.X, s.Y, s.FontSize, s.AlwaysOnTop) =
            (DisplayMode.Analog, LayoutChoice.Vertical, ThemeChoice.Light, -1200, 40, 32, false);
        Assert.Null(new SettingsStore(_folder).Save(s));

        var (loaded, problem) = new SettingsStore(_folder).Load();
        Assert.Null(problem);
        Assert.Equivalent(s, loaded, strict: true);
    }

    [Fact]
    public void Old_settings_are_imported_once()
    {
        var old = Path.Combine(_folder, "old");
        var store = new SettingsStore(Path.Combine(_folder, "new"));
        var s = AppSettings.CreateDefault();
        s.FontSize = 40;
        new SettingsStore(old).Save(s);
        store.ImportFrom(old);
        Assert.Equal(40, store.Load().Settings.FontSize);

        s.FontSize = 30;
        new SettingsStore(old).Save(s);
        store.ImportFrom(old);
        Assert.Equal(40, store.Load().Settings.FontSize);
    }

    [Fact]
    public void Settings_are_not_in_a_folder_the_uninstaller_deletes()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        Assert.False(SettingsStore.DefaultFolder.StartsWith(local + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{"mode":"Sundial"}""")]
    public void Damaged_file_is_backed_up_and_reset(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "settings.json"), content);
        var (loaded, problem) = new SettingsStore(_folder).Load();
        Assert.NotNull(problem);
        Assert.Single(loaded.Clocks);
        Assert.Equal(content, File.ReadAllText(Directory.GetFiles(_folder, "settings.damaged-*.json").Single()));
    }

    [Fact]
    public void Out_of_range_values_are_repaired()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "settings.json"),
            """{"clocks":[null,{"label":null}],"fontSize":9999,"opacity":0}""");
        var (s, problem) = new SettingsStore(_folder).Load();
        Assert.Null(problem);
        Assert.Equal("", Assert.Single(s.Clocks).Label);
        Assert.Equal((AppSettings.MaxFontSize, AppSettings.MinOpacity), (s.FontSize, s.Opacity));
    }

    [Fact]
    public void Only_one_clock_is_the_main_one()
    {
        var s = new AppSettings { Clocks = [new() { IsMain = true }, new() { IsMain = true }, new()] };
        s.Normalize();
        Assert.Equal([true, false, false], s.Clocks.Select(c => c.IsMain));
        s.SetMain(s.Clocks[2]);
        Assert.Equal([false, false, true], s.Clocks.Select(c => c.IsMain));
        s.SetMain(null);
        Assert.DoesNotContain(s.Clocks, c => c.IsMain);
    }

    [Fact]
    public void Failed_save_is_reported()
    {
        File.WriteAllText(_folder, "a file where the folder should be");
        try { Assert.NotNull(new SettingsStore(_folder).Save(new AppSettings())); }
        finally { File.Delete(_folder); }
    }
}

public class PlacementTests
{
    private static readonly PixelRect[] Screens = [new(0, 0, 1920, 1080), new(1920, 0, 2560, 1440)];

    [Theory]
    [InlineData(100, 100, 100, 100)] // already visible
    [InlineData(2000, 1300, 2000, 1240)] // off the bottom of the second screen
    [InlineData(-5000, 50, 0, 50)] // on a monitor that is gone
    public void Keeps_the_widget_on_a_screen(int x, int y, int expectedX, int expectedY) =>
        Assert.Equal(new PixelPoint(expectedX, expectedY), Place(new PixelRect(x, y, 500, 200)));

    [Fact]
    public void A_wide_widget_belongs_to_the_screen_holding_its_corner()
    {
        // Mostly on the second screen, but dropped with its corner on the first.
        var widget = new PixelRect(1800, 0, 1500, 200);
        Assert.Equal(Screens[0], Placement.HomeScreen(widget, Screens));
        Assert.Equal(new PixelPoint(420, 0), Place(widget));
    }

    private static PixelPoint Place(PixelRect window) => Placement.Fit(window, Placement.HomeScreen(window, Screens));
}

public class AnalogFaceTests
{
    [Fact]
    public void The_sun_or_moon_is_never_under_the_hour_or_minute_hand()
    {
        const double hourGap = 30, minuteGap = 25;
        for (var m = 0; m < 720; m++)
        {
            double hour = m / 2.0, minute = m % 60 * 6, place = AnalogFace.SymbolAngle(hour, hourGap, minute, minuteGap);
            Assert.True(Apart(place, hour) >= hourGap - 0.001 && Apart(place, minute) >= minuteGap - 0.001, $"covered at minute {m}");
            Assert.True(Apart(place, 180) <= hourGap + minuteGap, $"too far from 6 o'clock at minute {m}");
            if (Apart(180, hour) >= hourGap && Apart(180, minute) >= minuteGap) Assert.Equal(180, place);
        }

        static double Apart(double a, double b) => Math.Abs(Math.IEEERemainder(a - b, 360));
    }
}
