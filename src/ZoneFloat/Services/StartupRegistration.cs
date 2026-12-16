using Microsoft.Win32;

namespace ZoneFloat.Services;

/// <summary>"Start with Windows" for the current user. The registry entry itself is the stored preference.</summary>
internal static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", ValueName = "ZoneFloat";

    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string;
        }
    }

    /// <returns>Null on success, otherwise a message for the user.</returns>
    public static string? Set(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled) key.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue(ValueName, throwOnMissingValue: false);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return $"Start with Windows could not be changed: {e.Message}";
        }
    }

    /// <summary>Called by the uninstaller. Leaves the entry alone if it starts another copy.</summary>
    public static void RemoveOwn()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        if (key?.GetValue(ValueName) is string path
            && string.Equals(path.Trim('"'), Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) Set(false);
    }

    /// <summary>
    /// Repoints the entry when its exe is gone. The installed app also takes over from a loose copy,
    /// which would otherwise keep starting an old version.
    /// </summary>
    public static void RepairPath(bool isInstalled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        if (key?.GetValue(ValueName) is not string value) return;
        var path = value.Trim('"');
        if (!File.Exists(path) || (isInstalled && !string.Equals(path, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)))
            Set(true);
    }
}
