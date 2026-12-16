using System.Reflection;
using Avalonia.Threading;
using Velopack;
using Velopack.Sources;

namespace ZoneFloat.Services;

/// <summary>
/// Looks for a new version at startup and once a day, and downloads it in the background. A downloaded
/// update is installed the next time the app starts, or at once through <see cref="InstallOnExit"/>.
/// </summary>
internal sealed class UpdateService
{
    private static readonly TimeSpan CheckEvery = TimeSpan.FromDays(1);
    private readonly UpdateManager _manager = new(CreateSource());
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(15) };
    private DateTime _nextCheck = DateTime.MinValue;
    private bool _busy;

    /// <summary>Raised on the UI thread when <see cref="Status"/> or <see cref="ReadyVersion"/> changes.</summary>
    public event Action? Changed;

    public bool IsInstalled => _manager.IsInstalled;

    public string Status { get; private set; } = "";

    /// <summary>The version that is downloaded and waiting, or null.</summary>
    public string? ReadyVersion => _manager.IsInstalled ? _manager.UpdatePendingRestart?.Version.ToString() : null;

    public string CurrentVersion =>
        _manager.CurrentVersion?.ToString() ?? typeof(UpdateService).Assembly.GetName().Version!.ToString(3);

    public void Start(Func<bool> isEnabled)
    {
        if (!_manager.IsInstalled)
        {
            Status = "This copy was not installed, so it does not update itself.";
            return;
        }
        _timer.Tick += async (_, _) =>
        {
            // An hourly look at the clock also catches up after the computer has been asleep.
            _timer.Interval = TimeSpan.FromHours(1);
            if (isEnabled() && DateTime.UtcNow >= _nextCheck) await CheckAsync();
        };
        _timer.Start();
    }

    public async Task CheckAsync()
    {
        if (_busy || !_manager.IsInstalled) return;
        _busy = true;
        _nextCheck = DateTime.UtcNow + CheckEvery;
        Report("Checking for updates…");
        try
        {
            if (await _manager.CheckForUpdatesAsync() is { } update)
            {
                Report($"Downloading version {update.TargetFullRelease.Version}…");
                await _manager.DownloadUpdatesAsync(update);
            }
            Report(ReadyVersion is { } ready ? $"Version {ready} is ready." : "You have the latest version.");
        }
        catch (Exception)
        {
            // Offline, GitHub unreachable, disk full: the widget carries on, and the next check tries again.
            Report("Could not check for updates. ZoneFloat will try again tomorrow.");
        }
        finally
        {
            _busy = false;
        }
    }

    /// <summary>Starts the updater, which waits for this process to exit, installs, and opens the new version.</summary>
    public void InstallOnExit() => _manager.WaitExitThenApplyUpdates(_manager.UpdatePendingRestart, silent: true, restart: true);

    private void Report(string status)
    {
        Status = status;
        Changed?.Invoke();
    }

    private static IUpdateSource CreateSource()
    {
        var feed = typeof(UpdateService).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(a => a.Key == "UpdateFeed").Value!;
        return feed.StartsWith("https://", StringComparison.Ordinal)
            ? new GithubSource(feed, null, prerelease: false)
            : new SimpleFileSource(new DirectoryInfo(feed));
    }
}
