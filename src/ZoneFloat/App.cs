using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Threading;
using ZoneFloat.Models;
using ZoneFloat.Services;
using ZoneFloat.UI;

namespace ZoneFloat;

/// <summary>Owns the settings, the tray icon and the single widget window.</summary>
internal sealed class App : Application
{
    private readonly SettingsStore _store = new(SettingsStore.DefaultFolder);
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private IClassicDesktopStyleApplicationLifetime _desktop = null!;
    private WidgetWindow _widget = null!;
    private TrayIcon _tray = null!;
    private ChimeService? _chime;
    private NativeMenuItem _topmostItem = null!, _chimeItem = null!, _stopItem = null!, _updateItem = null!;
    private RegisteredWaitHandle? _showWait;

    /// <summary>Signalled by a second copy of the app, which then exits.</summary>
    public static EventWaitHandle? ShowRequested { get; set; }

    public static WindowIcon Icon => field ??= LoadIcon();

    public AppSettings Settings { get; private set; } = null!;
    public UpdateService Updates { get; } = new();

    public bool IsChiming => _chime?.IsPlaying == true;

    /// <summary>The hourly chime was switched on or off from the tray, or a chime started or ended.</summary>
    public event Action? ChimeChanged;

    public override void Initialize()
    {
        Name = "ZoneFloat";
        Styles.Add(Palette.ControlTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        _desktop = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;
        if (SettingsStore.OldFolder is { } oldFolder) _store.ImportFrom(oldFolder);
        (Settings, var problem) = _store.Load();
        _saveTimer.Tick += (_, _) => SaveNow();
        _desktop.Exit += (_, _) =>
        {
            SaveNow();
            _showWait?.Unregister(null);
            _chime?.Stop();
            _tray.Dispose();
        };

        ApplyTheme();
        _widget = new WidgetWindow(this);
        ActualThemeVariantChanged += (_, _) => _widget.Rebuild();
        CreateTray();
        _widget.Show();
        _chime = new ChimeService(() => Settings, OnChimePlayingChanged);
        _chime.Start();
        if (problem is not null) _widget.Notify(problem);

        if (ShowRequested is { } signal)
            _showWait = ThreadPool.RegisterWaitForSingleObject(signal,
                (_, _) => Dispatcher.UIThread.Post(_widget.Reveal), null, Timeout.Infinite, false);
        StartupRegistration.RepairPath(Updates.IsInstalled);
        Updates.Changed += OnUpdateChanged;
        Updates.Start(() => Settings.AutoUpdate);
        OnUpdateChanged();
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Call after any settings change: redraws the widget and saves shortly afterwards.</summary>
    public void Commit()
    {
        ApplyTheme();
        _topmostItem.IsChecked = Settings.AlwaysOnTop;
        _chimeItem.IsChecked = Settings.Chime;
        _chime?.Refresh();
        _widget.Rebuild();
        ScheduleSave();
    }

    /// <summary>Shows the chosen opacity for a moment, even where the widget would be solid.</summary>
    public void PreviewOpacity() => _widget.PreviewOpacity();

    /// <summary>Plays the current hour, even during quiet hours.</summary>
    public void PlayChime() => _chime?.PlayNow();

    /// <summary>Silences this chime only. The next hour chimes as usual.</summary>
    public void StopChime() => _chime?.Stop();

    private void OnChimePlayingChanged()
    {
        _widget.ShowStopButton();
        _stopItem.Header = _widget.StopChimeText;
        _stopItem.IsVisible = IsChiming;
        ChimeChanged?.Invoke();
        if (!IsChiming) _widget.TrimMemory(); // the sound took several megabytes
    }

    public void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void Exit() => _desktop.Shutdown();

    public void RestartToUpdate()
    {
        Updates.InstallOnExit();
        Exit();
    }

    private void OnUpdateChanged()
    {
        if (Updates.ReadyVersion is not { } version || _updateItem.IsVisible) return;
        _updateItem.Header = $"Restart to update to {version}";
        _updateItem.IsVisible = true;
        _widget.Rebuild();
    }

    private void SaveNow()
    {
        _saveTimer.Stop();
        if (_store.Save(Settings) is { } problem) _widget.Notify(problem);
    }

    private void ApplyTheme() => RequestedThemeVariant = Settings.Theme switch
    {
        ThemeChoice.Light => ThemeVariant.Light,
        ThemeChoice.Dark => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };

    private void CreateTray()
    {
        _topmostItem = new NativeMenuItem("Always on top")
        {
            ToggleType = MenuItemToggleType.CheckBox,
            IsChecked = Settings.AlwaysOnTop,
        };
        _topmostItem.Click += (_, _) => _widget.ToggleTopmost();
        _chimeItem = new NativeMenuItem("Chime every hour")
        {
            ToggleType = MenuItemToggleType.CheckBox,
            IsChecked = Settings.Chime,
        };
        _chimeItem.Click += (_, _) =>
        {
            Settings.Chime = !Settings.Chime;
            Commit();
            ChimeChanged?.Invoke();
        };
        _stopItem = new NativeMenuItem("Stop this chime") { IsVisible = false };
        _stopItem.Click += (_, _) => StopChime();
        _updateItem = new NativeMenuItem("Restart to update") { IsVisible = false };
        _updateItem.Click += (_, _) => RestartToUpdate();
        _tray = new TrayIcon
        {
            Icon = Icon,
            ToolTipText = "ZoneFloat",
            Menu =
            [
                _stopItem,
                Item("Show or hide clocks", _widget.ToggleVisible),
                Item("Add clock…", () => _widget.OpenAddClock()),
                Item("Settings…", _widget.OpenSettings),
                _topmostItem,
                _chimeItem,
                new NativeMenuItemSeparator(),
                _updateItem,
                Item("Exit", Exit),
            ],
        };
        _tray.Clicked += (_, _) => _widget.ToggleVisible();
        TrayIcon.SetIcons(this, [_tray]);

        static NativeMenuItem Item(string text, Action action)
        {
            var item = new NativeMenuItem(text);
            item.Click += (_, _) => action();
            return item;
        }
    }

    private static WindowIcon LoadIcon()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("zonefloat.ico")!;
        return new WindowIcon(stream);
    }
}
