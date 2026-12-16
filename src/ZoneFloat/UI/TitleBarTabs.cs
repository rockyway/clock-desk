using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace ZoneFloat.UI;

/// <summary>
/// A title bar that holds the window's tabs, as in Chrome. The roles tell Windows which part is which,
/// so dragging, double-clicking and the snap menu work as on any other window.
/// </summary>
internal static class TitleBarTabs
{
    public static void SetUp(Window window)
    {
        window.ExtendClientAreaToDecorationsHint = true;
        window.WindowDecorations = WindowDecorations.BorderOnly; // keeps the resize edges; the bar below replaces the rest
    }

    public static Control Create(Window window, string[] tabs, int selected, Action<int> select)
    {
        var palette = Palette.Current;
        var strip = new TabStrip
        {
            ItemsSource = tabs.Select(t => Tab(t)).ToList(),
            SelectedIndex = selected,
            ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 }),
            Margin = new Thickness(8, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            ClipToBounds = false,
        };
        strip.SelectionChanged += (_, _) =>
        {
            if (strip.SelectedIndex >= 0) select(strip.SelectedIndex);
        };

        var maximize = Caption("", "Maximize", WindowDecorationsElementRole.MaximizeButton,
            () => window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized,
            palette.Hover);
        var captions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Children =
            {
                Caption("", "Minimize", WindowDecorationsElementRole.MinimizeButton,
                    () => window.WindowState = WindowState.Minimized, palette.Hover),
                maximize,
                Caption(Ui.Close, "Close", WindowDecorationsElementRole.CloseButton, window.Close, CloseHover, Brushes.White),
            },
        };
        ShowState();
        window.PropertyChanged += OnWindowChanged;
        var bar = new Grid { Height = 40, Background = palette.Strip, Children = { strip, captions } };
        bar.DetachedFromVisualTree += (_, _) => window.PropertyChanged -= OnWindowChanged;
        WindowDecorationProperties.SetElementRole(bar, WindowDecorationsElementRole.TitleBar);
        return bar;

        void OnWindowChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Window.WindowStateProperty) ShowState();
        }

        void ShowState()
        {
            var maximized = window.WindowState == WindowState.Maximized;
            ((TextBlock)maximize.Content!).Text = maximized ? "" : "";
            AutomationProperties.SetName(maximize, maximized ? "Restore" : "Maximize");
        }

        Button Caption(string glyph, string name, WindowDecorationsElementRole role, Action action, IBrush hover,
            IBrush? hoverText = null)
        {
            var button = new Button
            {
                Content = new TextBlock { Text = glyph, FontFamily = Ui.IconFont, FontSize = 10 },
                Width = 46, Height = 32, Padding = default, CornerRadius = default, Focusable = false,
                Background = Brushes.Transparent, Foreground = palette.Text,
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
            };
            foreach (var state in new[] { "PointerOver", "Pressed" })
            {
                button.Resources["ButtonBackground" + state] = hover;
                button.Resources["ButtonForeground" + state] = hoverText ?? palette.Text;
            }
            AutomationProperties.SetName(button, name);
            button.Click += (_, _) => action(); // Avalonia passes the click on instead of letting Windows act on the role
            WindowDecorationProperties.SetElementRole(button, role);
            return button;
        }
    }

    private static readonly IBrush CloseHover = Brush.Parse("#C42B1C").ToImmutable();

    private static TabStripItem Tab(string text)
    {
        var tab = new TabStripItem { Content = text, Theme = TabTheme(Palette.Current), FocusAdorner = null };
        WindowDecorationProperties.SetElementRole(tab, WindowDecorationsElementRole.User);
        return tab;
    }

    private static ControlTheme TabTheme(Palette palette)
    {
        var theme = new ControlTheme(typeof(TabStripItem))
        {
            Setters =
            {
                new Setter(Layoutable.HeightProperty, 34.0),
                new Setter(Visual.ClipToBoundsProperty, false),
                new Setter(TemplatedControl.FontSizeProperty, 13.0),
                new Setter(TemplatedControl.ForegroundProperty, palette.Muted),
                new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<TabStripItem>((tab, _) => new Panel
                {
                    ClipToBounds = false,
                    Background = Brushes.Transparent, // the whole tab takes the mouse
                    Children =
                    {
                        new TabShape { Fill = palette.Back },
                        new Border { Name = "pill", CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 0, 6) },
                        new ContentPresenter
                        {
                            Margin = new Thickness(12, 0, 12, 6),
                            VerticalAlignment = VerticalAlignment.Center,
                            [!ContentPresenter.ContentProperty] = tab[!ContentControl.ContentProperty],
                        },
                        new Border
                        {
                            Name = "ring", CornerRadius = new CornerRadius(6), Margin = new Thickness(2, 2, 2, 6),
                            BorderThickness = new Thickness(2), BorderBrush = palette.Accent,
                        },
                    },
                })),
            },
        };
        // Hidden by a style, because a value set in the template would win over the styles below.
        theme.Children.Add(new Style(x => x.Nesting().Template().OfType<TabShape>())
            { Setters = { new Setter(Visual.IsVisibleProperty, false) } });
        theme.Children.Add(new Style(x => x.Nesting().Template().Name("ring"))
            { Setters = { new Setter(Visual.IsVisibleProperty, false) } });
        theme.Children.Add(new Style(x => x.Nesting().Class(":pointerover"))
            { Setters = { new Setter(TemplatedControl.ForegroundProperty, palette.Text) } });
        theme.Children.Add(new Style(x => x.Nesting().Class(":selected"))
            { Setters = { new Setter(TemplatedControl.ForegroundProperty, palette.Text) } });
        theme.Children.Add(new Style(x => x.Nesting().Class(":pointerover").Template().Name("pill"))
            { Setters = { new Setter(Border.BackgroundProperty, palette.Hover) } });
        theme.Children.Add(new Style(x => x.Nesting().Class(":selected").Template().Name("pill"))
            { Setters = { new Setter(Border.BackgroundProperty, Brushes.Transparent) } });
        theme.Children.Add(new Style(x => x.Nesting().Class(":selected").Template().OfType<TabShape>())
            { Setters = { new Setter(Visual.IsVisibleProperty, true) } });
        theme.Children.Add(new Style(x => x.Nesting().Class(":focus-visible").Template().Name("ring"))
            { Setters = { new Setter(Visual.IsVisibleProperty, true) } });
        return theme;
    }

    /// <summary>The active tab: rounded at the top, curving outwards at the bottom into the page.</summary>
    private sealed class TabShape : Control
    {
        private const double R = 8;

        public required IBrush Fill { get; init; }

        public TabShape() => ClipToBounds = false;

        public override void Render(DrawingContext context)
        {
            double w = Bounds.Width, h = Bounds.Height;
            var corner = new Size(R, R);
            var shape = new StreamGeometry();
            using (var g = shape.Open())
            {
                g.BeginFigure(new Point(-R, h), true);
                g.ArcTo(new Point(0, h - R), corner, 0, false, SweepDirection.CounterClockwise);
                g.LineTo(new Point(0, R));
                g.ArcTo(new Point(R, 0), corner, 0, false, SweepDirection.Clockwise);
                g.LineTo(new Point(w - R, 0));
                g.ArcTo(new Point(w, R), corner, 0, false, SweepDirection.Clockwise);
                g.LineTo(new Point(w, h - R));
                g.ArcTo(new Point(w + R, h), corner, 0, false, SweepDirection.CounterClockwise);
                g.EndFigure(true);
            }
            context.DrawGeometry(Fill, null, shape);
        }
    }
}
