using Avalonia;
using Avalonia.Controls;

namespace ZoneFloat;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Session-local names: each Remote Desktop session gets its own widget.
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ZoneFloat.Show");
        using var mutex = new Mutex(false, @"Local\ZoneFloat.Instance");
        bool first;
        try { first = mutex.WaitOne(0); }
        catch (AbandonedMutexException) { first = true; }
        if (!first)
        {
            show.Set();
            return 0;
        }

        App.ShowRequested = show;
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    // Software rendering: the widget repaints a small area once a second, so a GPU context would only
    // cost memory, and Remote Desktop sessions often have no GPU at all.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software] });
}
