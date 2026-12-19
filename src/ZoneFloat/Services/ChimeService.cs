using System.Runtime.InteropServices;
using Avalonia.Threading;
using ZoneFloat.Models;

namespace ZoneFloat.Services;

/// <summary>Chimes on every full hour, and optionally every quarter, of the main clock, or of the computer's own time when there is none.</summary>
/// <param name="playingChanged">Called when a chime starts and when it ends or is stopped.</param>
internal sealed partial class ChimeService(Func<AppSettings> settings, Action playingChanged)
{
    /// <summary>A chime later than this, e.g. after the computer slept, would tell the wrong time.</summary>
    private static readonly TimeSpan MaxLate = TimeSpan.FromSeconds(10);

    private readonly DispatcherTimer _timer = new(), _end = new();
    private DateTimeOffset _next, _chimed;
    private GCHandle _sound;
    private int _plays;
    private bool _on;

    public bool IsPlaying { get; private set; }

    public void Start()
    {
        _timer.Tick += (_, _) => Tick();
        _end.Tick += (_, _) => Stop();
        Refresh();
    }

    /// <summary>Call after any settings change.</summary>
    public void Refresh()
    {
        var on = settings().Chime;
        // Only when it was just turned off: "Play now" also works while the hourly chime is off.
        if (_on && !on) Stop();
        _on = on;
        if (on) Schedule(ClockService.UtcNow);
        else _timer.Stop();
    }

    public void PlayNow() => Play(TimeZoneInfo.ConvertTime(ClockService.UtcNow, Zone(settings())).Hour, 0);

    public void Stop()
    {
        if (!IsPlaying) return;
        Silence();
        IsPlaying = false;
        playingChanged();
    }

    private void Silence()
    {
        _plays++; // drops a sound that is still being made
        _end.Stop();
        if (!_sound.IsAllocated) return;
        PlaySound(0, 0, 0);
        _sound.Free();
    }

    private void Tick()
    {
        var now = ClockService.UtcNow;
        // A small clock correction backwards must not repeat the hour.
        if (IsDue(_next, now) && _next != _chimed)
        {
            _chimed = _next;
            var s = settings();
            var local = TimeZoneInfo.ConvertTime(_next, Zone(s));
            if (!IsQuiet(s, local.Hour)) Play(local.Hour, local.Minute / 15 % 4);
        }
        Schedule(now);
    }

    private void Schedule(DateTimeOffset now)
    {
        _next = NextChime(now, Zone(settings()), settings().ChimeQuarters);
        // Looks again every minute, in case the computer slept or its clock or time zone changed.
        var wait = _next - now + TimeSpan.FromMilliseconds(5);
        _timer.Stop();
        _timer.Interval = wait < TimeSpan.FromMinutes(1) ? wait : TimeSpan.FromMinutes(1);
        _timer.Start();
    }

    /// <param name="quarter">0 on the hour, otherwise 1 to 3 for a quarter past, half past and a quarter to.</param>
    private async void Play(int hour, int quarter)
    {
        Silence();
        var play = _plays;
        if (!IsPlaying)
        {
            IsPlaying = true;
            playingChanged();
        }
        var (strikes, volume) = (Strikes(hour), settings().ChimeVolume);
        var length = quarter == 0 ? ChimeSound.Duration(strikes) : ChimeSound.QuarterDuration(quarter);
        var sound = await Task.Run(() => quarter == 0 ? ChimeSound.Render(strikes, volume) : ChimeSound.RenderQuarter(quarter, volume));
        if (play != _plays) return;
        // Windows reads the sound from this memory while it plays, so it must stay put until then.
        _sound = GCHandle.Alloc(sound, GCHandleType.Pinned);
        PlaySound(_sound.AddrOfPinnedObject(), 0, Async | NoDefault | FromMemory);
        _end.Interval = TimeSpan.FromSeconds(length + 1);
        _end.Start();
    }

    private static TimeZoneInfo Zone(AppSettings s) =>
        s.Clocks.Find(c => c.IsMain) is { } main && ClockService.FindZone(main.TimeZoneId) is { } zone ? zone : TimeZoneInfo.Local;

    /// <summary>The next full hour on that zone's clock, which is not a full hour UTC in places like India.</summary>
    internal static DateTimeOffset NextHour(DateTimeOffset now, TimeZoneInfo zone) =>
        now.AddTicks(TimeSpan.TicksPerHour - TimeZoneInfo.ConvertTime(now, zone).Ticks % TimeSpan.TicksPerHour);

    /// <summary>The next quarter of an hour on that zone's clock (Kathmandu is 45 minutes off UTC).</summary>
    internal static DateTimeOffset NextQuarter(DateTimeOffset now, TimeZoneInfo zone) =>
        now.AddTicks(TimeSpan.TicksPerHour / 4 - TimeZoneInfo.ConvertTime(now, zone).Ticks % (TimeSpan.TicksPerHour / 4));

    private static DateTimeOffset NextChime(DateTimeOffset now, TimeZoneInfo zone, bool quarters) =>
        quarters ? NextQuarter(now, zone) : NextHour(now, zone);

    internal static bool IsDue(DateTimeOffset hour, DateTimeOffset now) => now >= hour && now - hour <= MaxLate;

    /// <summary>1 to 12, as on a 12-hour dial.</summary>
    internal static int Strikes(int hour) => (hour + 11) % 12 + 1;

    /// <summary>From the first hour up to, but not including, the last one. It may run past midnight.</summary>
    internal static bool IsQuiet(AppSettings s, int hour) => s.QuietHours &&
        (s.QuietFrom <= s.QuietUntil ? hour >= s.QuietFrom && hour < s.QuietUntil : hour >= s.QuietFrom || hour < s.QuietUntil);

    private const uint Async = 0x1, NoDefault = 0x2, FromMemory = 0x4;

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PlaySound(nint sound, nint module, uint flags);
}
