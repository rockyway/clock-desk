using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace ZoneFloat.Services;

/// <summary>Knows whether the widget covers another app's window or only the desktop.</summary>
internal sealed partial class WindowsBehind
{
    private const uint NextBelow = 2, EventForeground = 0x3, EventMoveEnd = 0xB, EventMinimizeStart = 0x16, EventMinimizeEnd = 0x17;
    private const int ExtendedStyle = -20, ClickThrough = 0x20, FrameBounds = 9, Cloaked = 14;
    private const uint AlphaIsSet = 2;

    private static Action? s_windowsChanged;

    // Nothing here runs on a schedule, to save energy: Windows says when to look.
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(150);
    private readonly DispatcherTimer _soon = new();
    private readonly IntPtr _widget;
    private IntPtr _hook;

    /// <summary>The message that brings news of windows opening, closing, minimizing and maximizing.</summary>
    public static uint ShellMessage { get; } = RegisterWindowMessage("SHELLHOOK");

    /// <param name="check">Called on this thread whenever the answer may have changed.</param>
    public WindowsBehind(IntPtr widget, Action check)
    {
        _widget = widget;
        _soon.Tick += (_, _) =>
        {
            _soon.Stop();
            check();
        };
    }

    /// <summary>Looks once, after a delay. Asking again starts the delay over.</summary>
    public void CheckIn(TimeSpan delay)
    {
        _soon.Stop();
        _soon.Interval = delay;
        _soon.Start();
    }

    public void OnShellMessage(IntPtr wParam)
    {
        // Created, destroyed, activated, and "about to be minimized or maximized".
        if (_hook != 0 && ((int)wParam & 0x7FFF) is (1 or 2 or 4 or 5)) CheckIn(Settle);
    }

    public unsafe void Watch(bool on)
    {
        if (on == (_hook != 0)) return;
        if (on)
        {
            s_windowsChanged = () => CheckIn(Settle);
            _hook = SetWinEventHook(EventForeground, EventMinimizeEnd, 0, &OnEvent, 0, 0, 0);
            RegisterShellHookWindow(_widget);
        }
        else
        {
            UnhookWinEvent(_hook);
            DeregisterShellHookWindow(_widget);
            _hook = 0;
            s_windowsChanged = null;
            _soon.Stop();
        }
    }

    /// <summary>True when a window that the user can see lies, even partly, beneath this one.</summary>
    public bool Any()
    {
        if (!GetWindowRect(_widget, out var area)) return true;
        for (var window = GetWindow(_widget, NextBelow); window != 0; window = GetWindow(window, NextBelow))
            if (IsWindowVisible(window) && Overlap(area, window) && IsSeen(window)) return true;
        return false;
    }

    private static bool Overlap(Rect area, IntPtr window)
    {
        // The plain rectangle includes invisible resize borders, which reach onto the next monitor.
        if (DwmGetWindowAttribute(window, FrameBounds, out Rect r, Unsafe.SizeOf<Rect>()) != 0 && !GetWindowRect(window, out r)) return false;
        return Math.Min(area.Right, r.Right) - Math.Max(area.Left, r.Left) > 1
            && Math.Min(area.Bottom, r.Bottom) - Math.Max(area.Top, r.Top) > 1;
    }

    private static unsafe bool IsSeen(IntPtr window)
    {
        if (IsIconic(window)) return false;
        // Store apps that are suspended, and windows on another virtual desktop, count as visible but are cloaked.
        if (DwmGetWindowAttribute(window, Cloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
        // Screen overlays, which the mouse goes straight through, and windows faded out completely.
        if ((GetWindowLong(window, ExtendedStyle) & ClickThrough) != 0) return false;
        if (GetLayeredWindowAttributes(window, out _, out var alpha, out var flags) && (flags & AlphaIsSet) != 0 && alpha == 0) return false;
        GetWindowThreadProcessId(window, out var process);
        if (process == Environment.ProcessId) return false;
        var name = stackalloc char[32];
        var length = GetClassName(window, name, 32);
        return new ReadOnlySpan<char>(name, length) is not ("Progman" or "WorkerW"); // the desktop itself
    }

    [UnmanagedCallersOnly]
    private static void OnEvent(IntPtr hook, uint type, IntPtr window, int objectId, int childId, uint thread, uint time)
    {
        if (type is EventForeground or EventMoveEnd or EventMinimizeStart or EventMinimizeEnd) s_windowsChanged?.Invoke();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [LibraryImport("user32.dll")]
    private static unsafe partial IntPtr SetWinEventHook(uint first, uint last, IntPtr module,
        delegate* unmanaged<IntPtr, uint, IntPtr, int, int, uint, uint, void> callback, uint process, uint thread, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnhookWinEvent(IntPtr hook);

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterWindowMessage(string name);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterShellHookWindow(IntPtr window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeregisterShellHookWindow(IntPtr window);

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetWindow(IntPtr window, uint relation);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(IntPtr window, out Rect rect);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(IntPtr window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(IntPtr window);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static partial int GetWindowLong(IntPtr window, int index);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetLayeredWindowAttributes(IntPtr window, out uint colorKey, out byte alpha, out uint flags);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(IntPtr window, out int process);

    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW")]
    private static unsafe partial int GetClassName(IntPtr window, char* name, int size);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmGetWindowAttribute(IntPtr window, int attribute, out Rect value, int size);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
}
