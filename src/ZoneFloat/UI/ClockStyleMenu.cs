using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneFloat.Models;

namespace ZoneFloat.UI;

/// <summary>The main clock, colour and clock face choices for one clock, shared by the widget menu and Settings.</summary>
internal static class ClockStyleMenu
{
    public static MenuItem MainClock(ClockConfig clock, AppSettings settings, Action changed)
    {
        var item = new MenuItem
        {
            Header = "I am here (main clock)", ToggleType = MenuItemToggleType.CheckBox, IsChecked = clock.IsMain,
        };
        item.Click += (_, _) =>
        {
            settings.SetMain(clock.IsMain ? null : clock);
            changed();
        };
        return item;
    }

    public static MenuItem Colors(ClockConfig clock, Action changed)
    {
        var menu = new MenuItem { Header = "Color" };
        var selected = ClockColor.Find(clock.Color);
        Add("Default", null, Palette.Current.Text);
        foreach (var color in ClockColor.All) Add(color.Name, color.Name, color.Current);
        return menu;

        void Add(string text, string? value, IBrush brush)
        {
            var header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    new Ellipse { Width = 14, Height = 14, Fill = brush, VerticalAlignment = VerticalAlignment.Center },
                    new TextBlock { Text = text },
                },
            };
            menu.Items.Add(Option(header, selected?.Name == value, () => clock.Color = value, changed));
        }
    }

    public static MenuItem Faces(ClockConfig clock, Action changed)
    {
        var menu = new MenuItem { Header = "Clock face" };
        foreach (var face in Enum.GetValues<FaceStyle>())
        {
            var header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                Children =
                {
                    // Each face looks different by day and by night, so show both.
                    Preview(face, 10),
                    Preview(face, 22),
                    new TextBlock { Text = face.ToString(), VerticalAlignment = VerticalAlignment.Center },
                },
            };
            menu.Items.Add(Option(header, clock.Face == face, () => clock.Face = face, changed));
        }
        return menu;
    }

    private static AnalogFace Preview(FaceStyle face, int hour)
    {
        var preview = new AnalogFace(face) { Width = 44, Height = 44 };
        preview.Update(new DateTime(2026, 1, 1, hour, 9, 0), false);
        return preview;
    }

    public static MenuItem Background(AppSettings settings, Action changed)
    {
        var menu = new MenuItem { Header = "Background" };
        foreach (var percent in new[] { 100, 75, 50, 25, 0 })
        {
            var text = percent switch { 100 => "Solid", 0 => "None", _ => $"{percent}%" };
            menu.Items.Add(Option(new TextBlock { Text = text }, Math.Abs(settings.BackgroundOpacity * 100 - percent) < 0.5,
                () => settings.BackgroundOpacity = percent / 100.0, changed));
        }
        return menu;
    }

    private static MenuItem Option(Control header, bool selected, Action set, Action changed)
    {
        var item = new MenuItem { Header = header, ToggleType = MenuItemToggleType.Radio, IsChecked = selected };
        item.Click += (_, _) =>
        {
            set();
            changed();
        };
        return item;
    }
}
