using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ZoneFloat.Models;
using ZoneFloat.Services;

namespace ZoneFloat.UI;

internal sealed partial class WidgetWindow : Window
{
    private const uint WmSettingChange = 0x1A, WmTimeChange = 0x1E, WmDisplayChange = 0x7E,
        WmPowerBroadcast = 0x218, WmEnterSizeMove = 0x231, WmExitSizeMove = 0x232, WmHotKey = 0x312;
    private const int StopHotKey = 1;

    private readonly App _app;
    private readonly DispatcherTimer _timer = new();

    /// <summary>Keeps the hover bar up for a moment when the mouse slips past the edge.</summary>
    private readonly DispatcherTimer _hoverTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly List<ClockCell> _cells = [];
    private readonly MemoryTrimmer _trimmer;
    private WindowsBehind? _behind;
    private WrapPanel? _clocks;
    private Border? _root;
    private DateTime _previewUntil;
    private int _checkedMinute;
    private Control? _hoverBar, _stopButton;
    private Window? _dialog;
    private string? _notice;
    private bool _moving, _hasStopHotKey;

    private AppSettings Settings => _app.Settings;

    public WidgetWindow(App app)
    {
        _app = app;
        Title = "ZoneFloat";
        Icon = App.Icon;
        WindowDecorations = WindowDecorations.None;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;
        CanResize = false;
        ShowInTaskbar = false;
        if (Settings is { X: { } x, Y: { } y }) Position = new PixelPoint(x, y);

        _trimmer = new MemoryTrimmer(() => _dialog is not null || IsMouseOver());
        _timer.Tick += (_, _) => Tick();
        Opened += (_, _) => { Place(); ApplyOpacity(); Tick(); _trimmer.Request(); };
        PointerEntered += (_, _) =>
        {
            _hoverTimer.Stop();
            if (_hoverBar is not null) _hoverBar.IsVisible = true;
        };
        PointerExited += (_, _) => _hoverTimer.Start();
        _hoverTimer.Tick += (_, _) =>
        {
            _hoverTimer.Stop();
            if (_hoverBar is not null) _hoverBar.IsVisible = false;
            _trimmer.Request(); // tooltips and buttons under the mouse load several megabytes
        };
        // The trim after startup comes before everything has loaded, so follow it up once.
        DispatcherTimer.RunOnce(_trimmer.Request, TimeSpan.FromSeconds(90));
        SizeChanged += (_, _) => Dispatcher.UIThread.Post(Place);
        Win32Properties.AddWndProcHookCallback(this, WndProc);
        Rebuild();
    }

    // ---- Content ----

    public void Rebuild()
    {
        var palette = Palette.Current;
        Topmost = Settings.AlwaysOnTop;

        var clocks = _clocks = new WrapPanel
        {
            Orientation = Settings.Layout == LayoutChoice.Horizontal ? Orientation.Horizontal : Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        WrapToScreen(HomeScreen());
        _cells.Clear();
        var headerWidth = Settings.Clocks.Select(c => ClockCell.HeaderWidth(c, Settings)).DefaultIfEmpty().Max();
        foreach (var config in Settings.Clocks) _cells.Add(new ClockCell(config, Settings, palette, headerWidth));
        // In a column the label sits close to the next face, so leave a gap to show which face it belongs to.
        if (clocks.Orientation == Orientation.Vertical)
            foreach (var cell in _cells) cell.Margin = new Thickness(0, 0, 0, (Settings.Compact ? 8 : 12) + Math.Max(0, Settings.FontSize - 30) * 0.3);
        clocks.Children.AddRange(_cells);

        var body = new StackPanel();
        // The hover bar lies over the clocks, so the widget neither grows nor moves under the mouse.
        // Messages and the empty widget keep a fixed bar, because there it would cover their buttons.
        var hover = !Settings.Compact && Settings.AutoHideTitleBar && _notice is null && _cells.Count > 0;
        _hoverBar = hover ? HoverBar(palette) : null;
        if (!Settings.Compact && !hover) body.Children.Add(TitleBar(palette));
        if (_notice is not null) body.Children.Add(Notice(_notice, palette));
        if (_cells.Count > 0) body.Children.Add(clocks);
        else
        {
            var add = new Button
            {
                Content = "Add a clock", Margin = new Thickness(16), HorizontalAlignment = HorizontalAlignment.Center,
            };
            add.Click += (_, _) => OpenAddClock();
            body.Children.Add(add);
        }

        var content = new Panel { Children = { body } };
        if (_hoverBar is not null) content.Children.Add(_hoverBar);
        content.Children.Add(_stopButton = StopButton(palette));
        var root = _root = new Border
        {
            Background = Palette.Fade(palette.Back, Settings.BackgroundOpacity),
            BorderBrush = Palette.Fade(palette.Line, Settings.BackgroundOpacity),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(4, Settings.Compact ? 3 : 2, 4, Settings.Compact ? 3 : 6),
            MinWidth = _hoverBar is null ? 0 : _app.Updates.ReadyVersion is null ? 148 : 174, // room for the buttons over a single small clock
            Child = content,
        };
        root.PointerPressed += OnRootPressed;
        root.ContextRequested += (_, e) =>
        {
            e.Handled = true;
            BuildMenu(CellAt(e.Source)).Open(root);
        };
        Content = root;
        ApplyOpacity();
        Tick();
    }

    private void ApplyOpacity()
    {
        var watch = IsVisible && Settings.SolidOverDesktop && Settings.Opacity < 1;
        if (watch && _behind is null && TryGetPlatformHandle() is { } handle) _behind = new WindowsBehind(handle.Handle, ApplyOpacity);
        _behind?.Watch(watch);
        var solid = watch && DateTime.UtcNow >= _previewUntil && _behind?.Any() == false;
        _root!.Opacity = solid ? 1 : Settings.Opacity;
    }

    public void PreviewOpacity()
    {
        _previewUntil = DateTime.UtcNow.AddSeconds(1.5);
        _behind?.CheckIn(TimeSpan.FromSeconds(1.6));
    }

    private Border HoverBar(Palette palette) => new()
    {
        Child = TitleButtons(),
        Background = palette.Back,
        CornerRadius = new CornerRadius(6),
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top,
        IsVisible = IsPointerOver || _hoverTimer.IsEnabled,
    };

    public string StopChimeText => _hasStopHotKey ? "Stop this chime (Ctrl+Alt+S)" : "Stop this chime";

    /// <summary>Lies over the clocks while a chime plays, whether or not the title bar shows.</summary>
    private Border StopButton(Palette palette)
    {
        var button = Ui.IconButton(Ui.Mute, StopChimeText, _app.StopChime, 30);
        button.Foreground = palette.Accent;
        return new Border
        {
            Child = button,
            Background = palette.Back,
            BorderBrush = palette.Accent,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            IsVisible = _app.IsChiming,
        };
    }

    /// <summary>
    /// Shows the stop button and takes Ctrl+Alt+S from every app, but only while a chime plays. The shortcut
    /// fails when another app already has it; the button then does not mention it.
    /// </summary>
    public void ShowStopButton()
    {
        if (TryGetPlatformHandle() is { } handle)
        {
            if (_hasStopHotKey) UnregisterHotKey(handle.Handle, StopHotKey);
            _hasStopHotKey = _app.IsChiming && RegisterHotKey(handle.Handle, StopHotKey, ControlAlt | NoRepeat, 'S');
        }
        if (_stopButton?.Parent is not Panel content) return;
        content.Children.Remove(_stopButton);
        content.Children.Add(_stopButton = StopButton(Palette.Current));
    }

    private StackPanel TitleButtons()
    {
        var digital = Settings.Mode == DisplayMode.Digital;
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                Ui.IconButton(Ui.Add, "Add clock (Ctrl+N)", () => OpenAddClock()),
                Ui.IconButton(digital ? Ui.Analog : Ui.Digital,
                    digital ? "Switch to analog (Ctrl+D)" : "Switch to digital (Ctrl+D)", ToggleMode),
                Ui.IconButton(Ui.Settings, "Settings (Ctrl+,)", OpenSettings),
                Ui.IconButton(Ui.Minimize, "Hide to tray", HideToTray),
                Ui.IconButton(Ui.Close, Settings.CloseToTray ? "Close to tray" : "Exit", Close),
            },
        };
        if (_app.Updates.ReadyVersion is { } version)
        {
            var update = Ui.IconButton(Ui.Update, $"Restart to update to {version}", _app.RestartToUpdate);
            update.Foreground = Palette.Current.Accent;
            buttons.Children.Insert(0, update);
        }
        return buttons;
    }

    private Control TitleBar(Palette palette)
    {
        var buttons = TitleButtons();
        DockPanel.SetDock(buttons, Dock.Right);
        return new DockPanel
        {
            Children =
            {
                buttons,
                new TextBlock
                {
                    Text = "ZoneFloat", FontSize = 12, Foreground = palette.Muted,
                    Margin = new Thickness(8, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };
    }

    private Control Notice(string text, Palette palette)
    {
        var dismiss = Ui.IconButton(Ui.Close, "Dismiss", () => { _notice = null; Rebuild(); }, 22);
        DockPanel.SetDock(dismiss, Dock.Right);
        return new DockPanel
        {
            MaxWidth = 360,
            Margin = new Thickness(8, 2, 2, 4),
            Children =
            {
                dismiss,
                new TextBlock { Text = text, FontSize = 12, Foreground = palette.Accent, TextWrapping = TextWrapping.Wrap },
            },
        };
    }

    public void Notify(string message)
    {
        if (_notice == message) return;
        _notice = message;
        Rebuild();
    }

    public void TrimMemory() => _trimmer.Request();

    private void Tick()
    {
        _timer.Stop();
        var now = ClockService.UtcNow;
        var main = _cells.Find(c => c.Config.IsMain && c.Zone is not null);
        foreach (var cell in _cells) cell.Update(now, main);
        if (!IsVisible) return;
        // Once a minute, along with the hands, in case Windows did not announce a change behind the widget.
        if (now.Minute != _checkedMinute)
        {
            _checkedMinute = now.Minute;
            ApplyOpacity();
        }
        // Wake just after the next change on screen, so an idle widget does no other work.
        var period = Settings.ShowSeconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
        var wait = period - now.Ticks % period;
        if (Settings.Mode == DisplayMode.Analog && !Settings.ShowSeconds)
        {
            // The analog hands glide to the next minute over its last seconds: wake for that, then once a frame.
            var glide = TimeSpan.TicksPerMinute - AnalogFace.GlideSeconds * TimeSpan.TicksPerSecond;
            var into = now.Ticks % TimeSpan.TicksPerMinute;
            wait = into >= glide ? Math.Min(AnalogFace.FrameTicks, wait) : glide - into;
        }
        _timer.Interval = TimeSpan.FromTicks(wait) + TimeSpan.FromMilliseconds(5);
        _timer.Start();
    }

    // ---- Commands ----

    private void ToggleMode()
    {
        Settings.Mode = Settings.Mode == DisplayMode.Digital ? DisplayMode.Analog : DisplayMode.Digital;
        _app.Commit();
    }

    private void ToggleCompact()
    {
        Settings.Compact = !Settings.Compact;
        _app.Commit();
    }

    private void ToggleFaceAndCityOnly()
    {
        Settings.FaceAndCityOnly = !Settings.FaceAndCityOnly;
        _app.Commit();
    }

    public void ToggleTopmost()
    {
        Settings.AlwaysOnTop = !Settings.AlwaysOnTop;
        _app.Commit();
    }

    private void MoveClock(ClockConfig clock, int step)
    {
        var from = Settings.Clocks.IndexOf(clock);
        var to = from + step;
        if (from < 0 || to < 0 || to >= Settings.Clocks.Count) return;
        (Settings.Clocks[from], Settings.Clocks[to]) = (Settings.Clocks[to], Settings.Clocks[from]);
        _app.Commit();
    }

    public void OpenAddClock(ClockConfig? replace = null) => OpenDialog(new AddClockWindow(replace, result =>
    {
        var index = replace is null ? -1 : Settings.Clocks.IndexOf(replace);
        if (index >= 0) Settings.Clocks[index] = result;
        else Settings.Clocks.Add(result);
        _app.Commit();
    }));

    public void OpenSettings() => OpenDialog(new SettingsWindow(_app, () => OpenAddClock()));

    private void OpenDialog(Window dialog)
    {
        _dialog?.Close();
        Reveal();
        _dialog = dialog;
        dialog.Closed += (_, _) => { if (_dialog == dialog) _dialog = null; _trimmer.Request(); };
        dialog.Topmost = Settings.AlwaysOnTop;
        dialog.Show(this);
        dialog.Activate();
    }

    public void Reveal()
    {
        if (!IsVisible) Show();
        Place();
        ApplyOpacity();
        Tick();
        Activate();
    }

    public void ToggleVisible()
    {
        if (IsVisible) HideToTray();
        else Reveal();
    }

    private void HideToTray()
    {
        _dialog?.Close();
        _timer.Stop();
        Hide();
        ApplyOpacity();
        _trimmer.Request();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // Never hold up a Windows sign-out or our own exit.
        if (e.CloseReason is not (WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown))
        {
            e.Cancel = true;
            if (Settings.CloseToTray) HideToTray();
            else Dispatcher.UIThread.Post(_app.Exit);
        }
        base.OnClosing(e);
    }

    // ---- Input ----

    private static ClockCell? CellAt(object? source) =>
        (source as Visual)?.GetSelfAndVisualAncestors().OfType<ClockCell>().FirstOrDefault();

    private void OnRootPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (CellAt(e.Source) is { Zone: null } broken) OpenAddClock(broken.Config);
        else BeginMoveDrag(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.Control) return;
        Action? action = e.Key switch
        {
            Key.N => () => OpenAddClock(),
            Key.OemComma => OpenSettings,
            Key.T => ToggleTopmost,
            Key.D => ToggleMode,
            Key.M => ToggleCompact,
            _ => null,
        };
        if (action is null) return;
        e.Handled = true;
        action();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.KeyModifiers != KeyModifiers.Control) return;
        e.Handled = true;
        Settings.FontSize = Math.Clamp(Settings.FontSize + Math.Sign(e.Delta.Y) * 2,
            AppSettings.MinFontSize, AppSettings.MaxFontSize);
        _app.Commit();
    }

    private ContextMenu BuildMenu(ClockCell? cell)
    {
        var menu = new ContextMenu();
        menu.Closed += (_, _) => _trimmer.Request();
        if (cell is not null)
        {
            var clock = cell.Config;
            var index = Settings.Clocks.IndexOf(clock);
            Add($"Change city for {clock.Label}…", () => OpenAddClock(clock));
            menu.Items.Add(ClockStyleMenu.MainClock(clock, Settings, _app.Commit));
            menu.Items.Add(ClockStyleMenu.Colors(clock, _app.Commit));
            if (Settings.Mode == DisplayMode.Analog) menu.Items.Add(ClockStyleMenu.Faces(clock, _app.Commit));
            Add("Move earlier", () => MoveClock(clock, -1)).IsEnabled = index > 0;
            Add("Move later", () => MoveClock(clock, 1)).IsEnabled = index < Settings.Clocks.Count - 1;
            Add($"Remove {clock.Label}", () => { Settings.Clocks.Remove(clock); _app.Commit(); });
            menu.Items.Add(new Separator());
        }
        Add("Add clock…", () => OpenAddClock(), Key.N);
        Check("Analog clocks", Settings.Mode == DisplayMode.Analog, ToggleMode, Key.D);
        if (Settings.Mode == DisplayMode.Analog)
            Check("Only face and city", Settings.FaceAndCityOnly, ToggleFaceAndCityOnly);
        menu.Items.Add(ClockStyleMenu.Background(Settings, _app.Commit));
        Check("Compact", Settings.Compact, ToggleCompact, Key.M);
        Check("Always on top", Settings.AlwaysOnTop, ToggleTopmost, Key.T);
        Add("Settings…", OpenSettings, Key.OemComma);
        menu.Items.Add(new Separator());
        Add("Hide to tray", HideToTray);
        if (_app.Updates.ReadyVersion is { } version) Add($"Restart to update to {version}", _app.RestartToUpdate);
        Add("Exit", _app.Exit);
        return menu;

        MenuItem Add(string text, Action action, Key? key = null)
        {
            // A TextBlock header keeps "_" in a clock name from turning into an access key.
            var item = new MenuItem { Header = new TextBlock { Text = text } };
            if (key is { } k) item.InputGesture = new KeyGesture(k, KeyModifiers.Control);
            item.Click += (_, _) => action();
            menu.Items.Add(item);
            return item;
        }

        void Check(string text, bool on, Action action, Key? key = null)
        {
            var item = Add(text, action, key);
            item.ToggleType = MenuItemToggleType.CheckBox;
            item.IsChecked = on;
        }
    }

    // ---- Position and Windows events ----

    /// <summary>
    /// Puts the widget at its saved spot, nudged on screen if needed. The nudge is never saved, so the
    /// widget goes back when a monitor returns or a Remote Desktop session regains its size.
    /// </summary>
    private void Place()
    {
        if (_moving || !IsVisible || Bounds.Width < 1 || HomeScreen() is not { } screen) return;
        WrapToScreen(screen); // if this changes the size, SizeChanged brings us back here
        var size = PixelSize.FromSize(Bounds.Size, RenderScaling);
        Position = Settings is { X: { } x, Y: { } y }
            ? Placement.Fit(new PixelRect(new PixelPoint(x, y), size), screen.Bounds)
            : new PixelPoint(screen.WorkingArea.Right - size.Width - 24, screen.WorkingArea.Y + 24);
    }

    private Screen? HomeScreen()
    {
        if (Settings is not { X: { } x, Y: { } y } || Screens.All.Count == 0) return Screens.Primary;
        var corner = new PixelRect(x, y, 1, 1);
        var bounds = Placement.HomeScreen(corner, Screens.All.Select(s => s.Bounds).ToList());
        return Screens.All.First(s => s.Bounds == bounds);
    }

    /// <summary>Clocks that do not fit across the screen, such as a vertical monitor, continue on another row.</summary>
    private void WrapToScreen(Screen? screen)
    {
        if (_clocks is null || screen is null) return;
        _clocks.MaxWidth = screen.WorkingArea.Width / screen.Scaling * 0.94;
        _clocks.MaxHeight = screen.WorkingArea.Height / screen.Scaling * 0.88;
    }

    /// <summary>Asks Windows, because IsPointerOver can stay true after a menu closes with the mouse elsewhere.</summary>
    private bool IsMouseOver() => IsVisible && GetCursorPos(out var mouse)
        && new PixelRect(Position, PixelSize.FromSize(Bounds.Size, RenderScaling)).Contains(new PixelPoint(mouse.X, mouse.Y));

    private void SaveDroppedPosition()
    {
        // A wide widget can hang over the next monitor, so the mouse says which screen was meant.
        var widget = new PixelRect(Position, PixelSize.FromSize(Bounds.Size, RenderScaling));
        var screen = GetCursorPos(out var mouse) && widget.Contains(new PixelPoint(mouse.X, mouse.Y))
            ? Screens.ScreenFromPoint(new PixelPoint(mouse.X, mouse.Y))
            : Screens.ScreenFromWindow(this);
        var corner = screen is null
            ? Position
            : new PixelPoint(Math.Max(Position.X, screen.Bounds.X), Math.Max(Position.Y, screen.Bounds.Y));
        (Settings.X, Settings.Y) = (corner.X, corner.Y);
        _app.ScheduleSave();
        Place();
        ApplyOpacity();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MousePoint
    {
        public int X, Y;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out MousePoint point);

    private const uint ControlAlt = 0x3, NoRepeat = 0x4000;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(nint window, int id);

    private IntPtr WndProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WindowsBehind.ShellMessage) _behind?.OnShellMessage(wParam);
        switch (message)
        {
            case WmHotKey when wParam == StopHotKey:
                _app.StopChime();
                handled = true;
                break;
            case WmEnterSizeMove:
                _moving = true;
                break;
            case WmExitSizeMove:
                _moving = false;
                Dispatcher.UIThread.Post(SaveDroppedPosition);
                break;
            case WmTimeChange or WmPowerBroadcast or WmSettingChange:
                Dispatcher.UIThread.Post(() =>
                {
                    TimeZoneInfo.ClearCachedData();
                    foreach (var cell in _cells) cell.ResolveZone();
                    Tick();
                });
                break;
            case WmDisplayChange:
                // Monitors come and go one at a time after docking or an RDP reconnect; let them settle.
                DispatcherTimer.RunOnce(() => { Rebuild(); Place(); }, TimeSpan.FromMilliseconds(600));
                break;
        }
        return IntPtr.Zero;
    }
}
