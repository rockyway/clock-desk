using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace ZoneFloat.UI;

/// <summary>A few options side by side in one track, for a choice that does not need a dropdown.</summary>
internal static class Segments
{
    public static Control Create(string name, string[] options, int selected, Action<int> select)
    {
        var palette = Palette.Current;
        var theme = SegmentTheme(palette);
        // A list box brings the arrow keys, and screen readers announce which option is selected.
        var list = new ListBox
        {
            ItemsSource = options.Select(o => new ListBoxItem { Content = o, Theme = theme, FocusAdorner = null }).ToList(),
            SelectedIndex = selected,
            SelectionMode = SelectionMode.AlwaysSelected,
            ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal }),
            Background = palette.Highlight,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(2),
            Height = 28,
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        AutomationProperties.SetName(list, name);
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedIndex >= 0) select(list.SelectedIndex);
        };

        // Round the whole track, where it never touches the selected colour.
        var ring = new Border
        {
            CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(2), BorderBrush = palette.Accent,
            IsVisible = false, IsHitTestVisible = false,
        };
        list.GotFocus += (_, e) => ring.IsVisible = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
        list.LostFocus += (_, _) => ring.IsVisible = false;
        return new Panel { HorizontalAlignment = HorizontalAlignment.Left, Children = { list, ring } };
    }

    private static ControlTheme SegmentTheme(Palette palette)
    {
        var theme = new ControlTheme(typeof(ListBoxItem))
        {
            Setters =
            {
                new Setter(Layoutable.WidthProperty, 84.0),
                new Setter(Layoutable.HeightProperty, 24.0),
                new Setter(TemplatedControl.FontSizeProperty, 13.0),
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
                new Setter(TemplatedControl.ForegroundProperty, palette.Muted),
                new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<ListBoxItem>((item, _) => new Border
                {
                    CornerRadius = new CornerRadius(4),
                    [!Border.BackgroundProperty] = item[!TemplatedControl.BackgroundProperty],
                    Child = new ContentPresenter
                    {
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        [!ContentPresenter.ContentProperty] = item[!ContentControl.ContentProperty],
                    },
                })),
            },
        };
        theme.Children.Add(State(x => x.Nesting().Class(":pointerover"), palette.Hover, palette.Text));
        theme.Children.Add(State(x => x.Nesting().Class(":selected"), palette.Selected, Brushes.White));
        theme.Children.Add(State(x => x.Nesting().Class(":selected").Class(":pointerover"), palette.SelectedHover, Brushes.White));
        return theme;

        static Style State(Func<Selector?, Selector> selector, IBrush back, IBrush text) => new(selector)
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, back),
                new Setter(TemplatedControl.ForegroundProperty, text),
            },
        };
    }
}
