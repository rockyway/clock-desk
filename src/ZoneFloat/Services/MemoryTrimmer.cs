using System.Runtime;
using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace ZoneFloat.Services;

/// <summary>
/// Hands memory back to Windows once things go quiet, after startup, a closed dialog or menu, or the mouse leaving. It runs once per
/// request and never on a schedule, because pages that are still needed have to be loaded again.
/// </summary>
internal sealed partial class MemoryTrimmer
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };

    /// <param name="isBusy">When true the trim is skipped; whatever is in use asks again when it is done.</param>
    public MemoryTrimmer(Func<bool> isBusy) => _timer.Tick += (_, _) =>
    {
        _timer.Stop();
        if (isBusy()) return;
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        SetProcessWorkingSetSizeEx(-1, -1, -1, 0);
    };

    public void Request()
    {
        _timer.Stop();
        _timer.Start();
    }

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetProcessWorkingSetSizeEx(nint process, nint minimum, nint maximum, uint flags);
}
