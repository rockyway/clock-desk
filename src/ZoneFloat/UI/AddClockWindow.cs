using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneFloat.Models;
using ZoneFloat.Services;

namespace ZoneFloat.UI;

/// <summary>Type a city, press Enter. Also used to give an existing clock another city.</summary>
internal sealed class AddClockWindow : Window
{
    private readonly TextBox _query = new() { PlaceholderText = "City, country, region or time zone" };
    private readonly TextBox _name = new() { PlaceholderText = "Display name" };
    private readonly ListBox _results = new() { Background = Brushes.Transparent };
    private readonly TextBlock _hint = new()
    {
        TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(24),
        VerticalAlignment = VerticalAlignment.Center, Foreground = Palette.Current.Muted,
    };
    private readonly Button _accept;
    private readonly Action<ClockConfig> _onAccept;
    private readonly ClockConfig? _replace;
    private CitySearch? _search;

    public AddClockWindow(ClockConfig? replace, Action<ClockConfig> onAccept)
    {
        _replace = replace;
        _onAccept = onAccept;
        Title = replace is null ? "Add clock" : $"Change city for {replace.Label}";
        Icon = App.Icon;
        Width = 480;
        Height = 480;
        MinWidth = 400;
        MinHeight = 320;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _accept = new Button { Content = replace is null ? "Add clock" : "Change city", IsEnabled = false };
        _accept.Classes.Add("accent");
        _accept.Click += (_, _) => Accept();
        var cancel = new Button { Content = "Cancel" };
        cancel.Click += (_, _) => Close();

        _results.ItemTemplate = new FuncDataTemplate<City>((city, _) => city is null ? null : Row(city));
        _results.SelectionChanged += (_, _) =>
        {
            _accept.IsEnabled = _results.SelectedItem is City;
            if (_results.SelectedItem is City city) _name.Text = city.Name;
        };
        _results.DoubleTapped += (_, _) => Accept();
        _query.TextChanged += (_, _) => Refresh();
        // Tunnel, so the arrow keys move through the results while the cursor stays in the text box.
        AddHandler(KeyDownEvent, OnPreviewKey, RoutingStrategies.Tunnel);
        Ui.SetUpDialog(this);

        var footer = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
            ColumnSpacing = 8,
            Margin = new Thickness(0, 12, 0, 0),
        };
        var label = new TextBlock { Text = "Display name", VerticalAlignment = VerticalAlignment.Center };
        Control[] cells = [label, _name, cancel, _accept];
        for (var i = 0; i < cells.Length; i++)
        {
            Grid.SetColumn(cells[i], i);
            footer.Children.Add(cells[i]);
        }
        DockPanel.SetDock(_query, Dock.Top);
        DockPanel.SetDock(footer, Dock.Bottom);
        Content = new DockPanel
        {
            Margin = new Thickness(16),
            Children = { _query, footer, new Panel { Margin = new Thickness(0, 10, 0, 0), Children = { _results, _hint } } },
        };
        Opened += async (_, _) =>
        {
            _query.Focus();
            Refresh();
            _search = await Task.Run(() => new CitySearch());
            Refresh();
        };
    }

    private static Control Row(City city)
    {
        var zone = ClockService.FindZone(city.TimeZoneId);
        var time = new TextBlock
        {
            Text = zone is null ? "" : ClockService.FormatTime(ClockService.Read(zone, DateTimeOffset.UtcNow).Time, true, false),
            FontFamily = Ui.Mono("Cascadia Mono"),
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(time, Dock.Right);
        return new DockPanel
        {
            Children = { time, new TextBlock { Text = city.Place, TextTrimming = TextTrimming.CharacterEllipsis } },
        };
    }

    private void Refresh()
    {
        var text = _query.Text?.Trim() ?? "";
        var found = _search?.Find(text) ?? [];
        _results.ItemsSource = found;
        _results.SelectedIndex = found.Count > 0 ? 0 : -1;
        _hint.IsVisible = found.Count == 0;
        _hint.Text = text.Length == 0 ? "Start typing a city, such as Singapore."
            : _search is null ? "Loading cities…"
            : $"No match for “{text}”. Try a larger city nearby, the country, or a time zone such as Europe/London.";
    }

    private void OnPreviewKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.Source is not Button)
        {
            e.Handled = true;
            Accept();
            return;
        }
        var step = e.Key switch { Key.Down => 1, Key.Up => -1, Key.PageDown => 8, Key.PageUp => -8, _ => 0 };
        if (step == 0 || _results.ItemCount == 0) return;
        _results.SelectedIndex = Math.Clamp(_results.SelectedIndex + step, 0, _results.ItemCount - 1);
        _results.ScrollIntoView(_results.SelectedIndex);
        e.Handled = true;
    }

    private void Accept()
    {
        if (_results.SelectedItem is not City city) return;
        var name = _name.Text?.Trim();
        var config = new ClockConfig
        {
            Label = string.IsNullOrEmpty(name) ? city.Name : name,
            City = city.Place,
            TimeZoneId = city.TimeZoneId,
            Color = _replace?.Color,
            IsMain = _replace?.IsMain ?? false,
            Face = _replace?.Face ?? FaceStyle.Classic,
        };
        Close();
        _onAccept(config);
    }
}
