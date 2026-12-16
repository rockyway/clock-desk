using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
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
    private NativeMenuItem _topmostItem = null!;
    private RegisteredWaitHandle? _showWait;

    /// <summary>Signalled by a second copy of the app, which then exits.</summary>
    public static EventWaitHandle? ShowRequested { get; set; }

    public static WindowIcon Icon => field ??= LoadIcon();

    public AppSettings Settings { get; private set; } = null!;

    public override void Initialize()
    {
        Name = "ZoneFloat";
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        _desktop = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;
        (Settings, var problem) = _store.Load();
        _saveTimer.Tick += (_, _) => SaveNow();
        _desktop.Exit += (_, _) =>
        {
            SaveNow();
            _showWait?.Unregister(null);
            _tray.Dispose();
        };

        ApplyTheme();
        _widget = new WidgetWindow(this);
        ActualThemeVariantChanged += (_, _) => _widget.Rebuild();
        CreateTray();
        _widget.Show();
        if (problem is not null) _widget.Notify(problem);

        if (ShowRequested is { } signal)
            _showWait = ThreadPool.RegisterWaitForSingleObject(signal,
                (_, _) => Dispatcher.UIThread.Post(_widget.Reveal), null, Timeout.Infinite, false);
        StartupRegistration.RepairPath();
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Call after any settings change: redraws the widget and saves shortly afterwards.</summary>
    public void Commit()
    {
        ApplyTheme();
        _topmostItem.IsChecked = Settings.AlwaysOnTop;
        _widget.Rebuild();
        ScheduleSave();
    }

    public void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void Exit() => _desktop.Shutdown();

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
        _tray = new TrayIcon
        {
            Icon = Icon,
            ToolTipText = "ZoneFloat",
            Menu =
            [
                Item("Show or hide clocks", _widget.ToggleVisible),
                Item("Add clock…", () => _widget.OpenAddClock()),
                Item("Settings…", _widget.OpenSettings),
                _topmostItem,
                new NativeMenuItemSeparator(),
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
