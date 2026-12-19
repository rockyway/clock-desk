using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ZoneFloat.Models;
using ZoneFloat.Services;

namespace ZoneFloat.UI;

/// <summary>Every change applies to the widget at once and is saved automatically.</summary>
internal sealed class SettingsWindow : Window
{
    private static readonly string[] MonoFonts =
        ["Cascadia Mono", "Cascadia Code", "Consolas", "JetBrains Mono", "Fira Code", "Source Code Pro", "Lucida Console", "Courier New"];

    private readonly App _app;
    private readonly StackPanel _clocks = new() { Spacing = 6 };
    private readonly Action _addClock;
    private int _tab;

    private AppSettings S => _app.Settings;

    public SettingsWindow(App app, Action addClock)
    {
        _app = app;
        _addClock = addClock;
        Title = "ZoneFloat settings";
        Icon = App.Icon;
        Width = 480;
        Height = 690;
        MinWidth = 400;
        MinHeight = 320;
        ShowInTaskbar = true; // so that it can be found again after Minimize
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Ui.SetUpDialog(this);
        TitleBarTabs.SetUp(this);
        Build();
        // Posted, because the theme buttons are themselves part of what is replaced.
        ActualThemeVariantChanged += (_, _) => Dispatcher.UIThread.Post(Build);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // A maximized window reaches past the screen on every side.
        if (change.Property == OffScreenMarginProperty) Padding = OffScreenMargin;
    }

    private void Build()
    {

        var add = new Button { Content = "Add clock…", Margin = new Thickness(0, 6, 0, 0) };
        add.Click += (_, _) => _addClock();
        FillClocks();

        (_clocks.Parent as Panel)?.Children.Remove(_clocks);
        Control[] pages =
        [
            Page(_clocks, add),
            Page(
                Heading("Clock"),
                Choice("Clock style", ["Digital", "Analog"], (int)S.Mode, i => S.Mode = (DisplayMode)i),
                Choice("Layout", ["Horizontal", "Vertical"], (int)S.Layout, i => S.Layout = (LayoutChoice)i),
                FontChoice(),
                Range("Size", AppSettings.MinFontSize, AppSettings.MaxFontSize, S.FontSize, v => $"{v:0}", v => S.FontSize = Math.Round(v)),
                Heading("Window"),
                Choice("Theme", ["System", "Light", "Dark"], (int)S.Theme, i => S.Theme = (ThemeChoice)i),
                Range("Background", 0, 1, S.BackgroundOpacity, v => $"{v * 100:0}%", v => S.BackgroundOpacity = Math.Round(v, 2)),
                Range("Opacity", AppSettings.MinOpacity, 1, S.Opacity, v => $"{v * 100:0}%", v =>
                {
                    S.Opacity = Math.Round(v, 2);
                    _app.PreviewOpacity();
                }),
                Toggle("Solid when no window is behind", S.SolidOverDesktop, v => S.SolidOverDesktop = v,
                    "Uses the opacity above only while the clocks cover another window."),
                Heading("Time and date"),
                Choice("UTC offset", ["Off", "By city", "Below"], !S.ShowOffset ? 0 : S.OffsetByCity ? 1 : 2,
                    i => (S.ShowOffset, S.OffsetByCity) = (i > 0, i == 1)),
                Toggle("24-hour time", S.Use24Hour, v => S.Use24Hour = v),
                Toggle("Show seconds", S.ShowSeconds, v => S.ShowSeconds = v,
                    "Uses more CPU: clocks redraw every second instead of every minute."),
                Toggle("Show date", S.ShowDate, v => S.ShowDate = v),
                Toggle("Show digital time under analog clocks", S.ShowTimeUnderAnalog, v => S.ShowTimeUnderAnalog = v),
                Toggle("Show only the face and city on analog clocks", S.FaceAndCityOnly, v => S.FaceAndCityOnly = v,
                    "Hides the time and date, whatever is chosen above. An offset by the city stays.")),
            Page(
                Toggle("Always on top", S.AlwaysOnTop, v => S.AlwaysOnTop = v),
                Toggle("Show the title bar only under the mouse", S.AutoHideTitleBar, v => S.AutoHideTitleBar = v),
                Toggle("Compact (never show the title bar; right-click for the menu)", S.Compact, v => S.Compact = v),
                Toggle("Closing the widget keeps it in the tray", S.CloseToTray, v => S.CloseToTray = v),
                StartupToggle(),
                Toggle("Update automatically", S.AutoUpdate, v => S.AutoUpdate = v,
                    "Asks GitHub for a new version when ZoneFloat starts and once a day. It does not go online for anything else."),
                UpdateStatus(),
                Heading("Chime"),
                ChimeToggle(),
                Toggle("Also chime every quarter hour", S.ChimeQuarters, v => S.ChimeQuarters = v,
                    "Plays the shorter Westminster quarter melody at a quarter past, half past and a quarter to, with no hour strikes."),
                Range("Volume", 0, 1, S.ChimeVolume, v => $"{v * 100:0}%", v => S.ChimeVolume = Math.Round(v, 2)),
                Toggle("Quiet hours", S.QuietHours, v => S.QuietHours = v, "No chime at night, or whenever you choose below."),
                Dropdown("Quiet from", Hours(), S.QuietFrom, i => S.QuietFrom = i),
                Dropdown("Quiet until", Hours(), S.QuietUntil, i => S.QuietUntil = i),
                PlayChime(),
                new TextBlock
                {
                    Text = "City data © GeoNames, CC BY 4.0", FontSize = 12, Margin = new Thickness(0, 16, 0, 0),
                    Foreground = Palette.Current.Muted,
                }),
        ];
        var bar = TitleBarTabs.Create(this, ["Clocks", "Appearance", "Behavior"], _tab, Select);
        DockPanel.SetDock(bar, Dock.Top);
        var body = new Panel();
        body.Children.AddRange(pages);
        Select(_tab);
        Content = new DockPanel { Children = { bar, body } };

        void Select(int tab)
        {
            _tab = tab;
            for (var i = 0; i < pages.Length; i++) pages[i].IsVisible = i == tab;
        }
    }

    private static ScrollViewer Page(params Control[] rows)
    {
        var panel = new StackPanel { Margin = new Thickness(16, rows[0] is TextBlock ? 4 : 16, 16, 16) };
        panel.Children.AddRange(rows);
        return new ScrollViewer { Content = panel };
    }

    private static TextBlock Heading(string text) => new()
    {
        Text = text, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Palette.Current.Muted,
        Margin = new Thickness(0, 12, 0, 4),
    };

    private void FillClocks()
    {
        _clocks.Children.Clear();
        for (var i = 0; i < S.Clocks.Count; i++) _clocks.Children.Add(ClockRow(i));
    }

    private Control ClockRow(int index)
    {
        var clock = S.Clocks[index];
        var name = new TextBox { Text = clock.Label, MinWidth = 60 };
        AutomationProperties.SetName(name, $"Name for {clock.City}");
        name.TextChanged += (_, _) =>
        {
            var text = name.Text ?? "";
            if (clock.Label == text) return;
            clock.Label = text;
            _app.Commit();
        };
        var city = new TextBlock
        {
            Text = clock.City, Foreground = Palette.Current.Muted, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        ToolTip.SetTip(city, $"{clock.City}\n{clock.TimeZoneId}");
        var up = Ui.IconButton(Ui.Up, "Move earlier", () => Move(index, index - 1), 30);
        var down = Ui.IconButton(Ui.Down, "Move later", () => Move(index, index + 1), 30);
        var remove = Ui.IconButton(Ui.Remove, "Remove", () =>
        {
            S.Clocks.Remove(clock);
            Changed();
        }, 30);
        up.IsEnabled = index > 0;
        down.IsEnabled = index < S.Clocks.Count - 1;

        Button style = null!;
        style = Ui.IconButton(Ui.Style, "Main clock, color and face", () => new ContextMenu
        {
            Items = { ClockStyleMenu.MainClock(clock, S, Changed), ClockStyleMenu.Colors(clock, Changed), ClockStyleMenu.Faces(clock, Changed) },
        }.Open(style), 30);
        if (ClockColor.Find(clock.Color) is { } color) style.Foreground = color.Current;

        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,Auto,Auto,Auto,Auto"), ColumnSpacing = 6 };
        Control[] cells = [name, city, style, up, down, remove];
        for (var i = 0; i < cells.Length; i++)
        {
            Grid.SetColumn(cells[i], i);
            row.Children.Add(cells[i]);
        }
        return row;

        void Move(int from, int to)
        {
            if (Math.Max(from, to) >= S.Clocks.Count) return;
            (S.Clocks[from], S.Clocks[to]) = (S.Clocks[to], S.Clocks[from]);
            Changed();
        }

        void Changed()
        {
            FillClocks();
            _app.Commit();
        }
    }

    private static Control Row(string label, Control editor)
    {
        AutomationProperties.SetName(editor, label);
        editor.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(editor, 1);
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("108,256"),
            Height = 36,
            Children = { new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center }, editor },
        };
    }

    /// <summary>Up to three options lie side by side, so each is one click away. Longer lists use a dropdown.</summary>
    private Control Choice(string label, string[] options, int selected, Action<int> set) =>
        options.Length <= 3 ? Buttons(label, options, selected, set) : Dropdown(label, options, selected, set);

    private Control Buttons(string label, string[] options, int selected, Action<int> set) =>
        Row(label, Segments.Create(label, options, selected, i =>
        {
            set(i);
            _app.Commit();
        }));

    private Control Dropdown(string label, string[] options, int selected, Action<int> set)
    {
        var box = new ComboBox
        {
            ItemsSource = options, SelectedIndex = selected, Width = 256, Height = 28, MinHeight = 28,
            FontSize = 13, Padding = new Thickness(10, 0, 0, 0), CornerRadius = new CornerRadius(6),
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0) return;
            set(box.SelectedIndex);
            _app.Commit();
        };
        return Row(label, box);
    }

    private Control FontChoice()
    {
        var installed = FontManager.Current.SystemFonts.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fonts = MonoFonts.Where(installed.Contains).ToList();
        if (!fonts.Contains(S.FontFamily)) fonts.Insert(0, S.FontFamily);
        return Dropdown("Font", [.. fonts], fonts.IndexOf(S.FontFamily), i => S.FontFamily = fonts[i]);
    }

    private Control Range(string label, double min, double max, double value, Func<double, string> format, Action<double> set)
    {
        var text = new TextBlock
        {
            Text = format(value), FontSize = 13, Width = 48, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
        };
        var slider = new Slider { Minimum = min, Maximum = max, Value = value, VerticalAlignment = VerticalAlignment.Center };
        // The theme's own measurements leave a loose gap around every slider.
        slider.Resources["SliderPreContentMargin"] = slider.Resources["SliderPostContentMargin"] = new GridLength(8);
        slider.Resources["SliderHorizontalThumbWidth"] = slider.Resources["SliderHorizontalThumbHeight"] = 16.0;
        AutomationProperties.SetName(slider, label);
        slider.ValueChanged += (_, e) =>
        {
            text.Text = format(e.NewValue);
            set(e.NewValue);
            _app.Commit();
        };
        DockPanel.SetDock(text, Dock.Right);
        return Row(label, new DockPanel { Children = { text, slider } });
    }

    private CheckBox Toggle(string label, bool value, Action<bool> set, string? note = null)
    {
        var box = new CheckBox { Content = label, IsChecked = value };
        if (note is not null)
        {
            box.Content = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = label },
                    new TextBlock { Text = note, FontSize = 12, Foreground = Palette.Current.Muted, TextWrapping = TextWrapping.Wrap },
                },
            };
            AutomationProperties.SetName(box, label);
            AutomationProperties.SetHelpText(box, note);
        }
        box.IsCheckedChanged += (_, _) =>
        {
            set(box.IsChecked == true);
            _app.Commit();
        };
        return box;
    }

    private string[] Hours() =>
        [.. Enumerable.Range(0, 24).Select(h => ClockService.FormatTime(DateTime.MinValue.AddHours(h), S.Use24Hour, false))];

    private Control ChimeToggle()
    {
        var box = Toggle("Chime every hour", S.Chime, v => S.Chime = v,
            "Plays a melody and strikes the hour, like an old wall clock. Follows the clock marked \"I am here\". To stop it, press Ctrl+Alt+S or the button on the widget.");
        box.AttachedToVisualTree += (_, _) => { _app.ChimeChanged += Show; Show(); };
        box.DetachedFromVisualTree += (_, _) => _app.ChimeChanged -= Show;
        return box;

        void Show() => box.IsChecked = S.Chime;
    }

    private Control PlayChime()
    {
        var button = new Button { Margin = new Thickness(0, 6, 0, 0) };
        button.Click += (_, _) =>
        {
            if (_app.IsChiming) _app.StopChime();
            else _app.PlayChime();
        };
        button.AttachedToVisualTree += (_, _) => { _app.ChimeChanged += Show; Show(); };
        button.DetachedFromVisualTree += (_, _) => _app.ChimeChanged -= Show;
        return button;

        void Show() => button.Content = _app.IsChiming ? "Stop" : "Play now";
    }

    private Control UpdateStatus()
    {
        var updates = _app.Updates;
        var status = new TextBlock
        {
            FontSize = 12, Foreground = Palette.Current.Muted, TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var button = new Button { Margin = new Thickness(0, 0, 10, 0), IsEnabled = updates.IsInstalled };
        button.Click += async (_, _) =>
        {
            if (updates.ReadyVersion is null) await updates.CheckAsync();
            else _app.RestartToUpdate();
        };
        DockPanel.SetDock(button, Dock.Left);
        var row = new DockPanel { Margin = new Thickness(0, 6, 0, 0), Children = { button, status } };
        row.AttachedToVisualTree += (_, _) => { updates.Changed += Show; Show(); };
        row.DetachedFromVisualTree += (_, _) => updates.Changed -= Show;
        return row;

        void Show()
        {
            button.Content = updates.ReadyVersion is null ? "Check now" : "Restart to update";
            status.Text = $"Version {updates.CurrentVersion}. {updates.Status}";
        }
    }

    private static Control StartupToggle()
    {
        var problem = new TextBlock { IsVisible = false, TextWrapping = TextWrapping.Wrap, Foreground = Palette.Current.Accent };
        var box = new CheckBox { Content = "Start with Windows", IsChecked = StartupRegistration.IsEnabled };
        box.IsCheckedChanged += (_, _) =>
        {
            problem.Text = StartupRegistration.Set(box.IsChecked == true);
            problem.IsVisible = problem.Text is not null;
        };
        return new StackPanel { Children = { box, problem } };
    }
}
