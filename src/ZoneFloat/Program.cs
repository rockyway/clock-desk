using Avalonia;
using Avalonia.Controls;
using Velopack;
using ZoneFloat.Services;

namespace ZoneFloat;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Must come first: the installer and updater start the exe with their own arguments, and a
        // downloaded update is installed here before anything else runs.
        VelopackApp.Build().OnBeforeUninstallFastCallback(_ => StartupRegistration.RemoveOwn()).Run();

        // Session-local names: each Remote Desktop session gets its own widget. A redirected settings
        // folder is part of the name, so a test run stays separate from the widget in everyday use.
        var folder = Environment.GetEnvironmentVariable("ZONEFLOAT_DATA")?.Replace('\\', '/').ToLowerInvariant();
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\ZoneFloat.Show{folder}");
        using var mutex = new Mutex(false, $@"Local\ZoneFloat.Instance{folder}");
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
