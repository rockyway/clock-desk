using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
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

    private AppSettings S => _app.Settings;

    public SettingsWindow(App app, Action addClock)
    {
        _app = app;
        Title = "ZoneFloat settings";
        Icon = App.Icon;
        Width = 480;
        Height = 600;
        MinWidth = 400;
        MinHeight = 320;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Ui.SetUpDialog(this);

        var add = new Button { Content = "Add clock…", Margin = new Thickness(0, 6, 0, 0) };
        add.Click += (_, _) => addClock();
        FillClocks();

        Content = new TabControl
        {
            Margin = new Thickness(8),
            Items =
            {
                Tab("Clocks", _clocks, add),
                Tab("Appearance",
                    Choice("Clock style", ["Digital", "Analog"], (int)S.Mode, i => S.Mode = (DisplayMode)i),
                    Choice("Layout", ["Horizontal", "Vertical"], (int)S.Layout, i => S.Layout = (LayoutChoice)i),
                    Choice("Theme", ["Same as Windows", "Light", "Dark"], (int)S.Theme, i => S.Theme = (ThemeChoice)i),
                    FontChoice(),
                    Range("Size", AppSettings.MinFontSize, AppSettings.MaxFontSize, S.FontSize, v => $"{v:0}", v => S.FontSize = Math.Round(v)),
                    Range("Opacity", AppSettings.MinOpacity, 1, S.Opacity, v => $"{v * 100:0}%", v => S.Opacity = Math.Round(v, 2)),
                    Toggle("24-hour time", S.Use24Hour, v => S.Use24Hour = v),
                    Toggle("Show seconds", S.ShowSeconds, v => S.ShowSeconds = v,
                        "Uses more CPU: clocks redraw every second instead of every minute."),
                    Toggle("Show date", S.ShowDate, v => S.ShowDate = v),
                    Toggle("Show UTC offset", S.ShowOffset, v => S.ShowOffset = v),
                    Toggle("Show digital time under analog clocks", S.ShowTimeUnderAnalog, v => S.ShowTimeUnderAnalog = v)),
                Tab("Behavior",
                    Toggle("Always on top", S.AlwaysOnTop, v => S.AlwaysOnTop = v),
                    Toggle("Show the title bar only under the mouse", S.AutoHideTitleBar, v => S.AutoHideTitleBar = v),
                    Toggle("Compact (never show the title bar; right-click for the menu)", S.Compact, v => S.Compact = v),
                    Toggle("Closing the widget keeps it in the tray", S.CloseToTray, v => S.CloseToTray = v),
                    StartupToggle(),
                    Toggle("Update automatically", S.AutoUpdate, v => S.AutoUpdate = v,
                        "Asks GitHub for a new version when ZoneFloat starts and once a day. It does not go online for anything else."),
                    UpdateStatus(),
                    new TextBlock
                    {
                        Text = "City data © GeoNames, CC BY 4.0", FontSize = 12, Margin = new Thickness(0, 16, 0, 0),
                        Foreground = Palette.Current.Muted,
                    }),
            },
        };
    }

    private static TabItem Tab(string title, params Control[] rows)
    {
        var panel = new StackPanel { Spacing = 6, Margin = new Thickness(4, 12, 16, 12) };
        panel.Children.AddRange(rows);
        return new TabItem { Header = new TextBlock { Text = title, FontSize = 16 }, Content = new ScrollViewer { Content = panel } };
    }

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
        Grid.SetColumn(editor, 1);
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("120,*"),
            MinHeight = 34,
            Children = { new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center }, editor },
        };
    }

    private Control Choice(string label, string[] options, int selected, Action<int> set)
    {
        var box = new ComboBox { ItemsSource = options, SelectedIndex = selected, HorizontalAlignment = HorizontalAlignment.Stretch };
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
        return Choice("Font", [.. fonts], fonts.IndexOf(S.FontFamily), i => S.FontFamily = fonts[i]);
    }

    private Control Range(string label, double min, double max, double value, Func<double, string> format, Action<double> set)
    {
        var text = new TextBlock
        {
            Text = format(value), Width = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
        };
        var slider = new Slider { Minimum = min, Maximum = max, Value = value, VerticalAlignment = VerticalAlignment.Center };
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
        updates.Changed += Show;
        Closed += (_, _) => updates.Changed -= Show;
        Show();
        DockPanel.SetDock(button, Dock.Left);
        return new DockPanel { Margin = new Thickness(0, 6, 0, 0), Children = { button, status } };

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
