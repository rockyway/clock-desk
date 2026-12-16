using System.Text.Json;
using ZoneFloat.Models;

namespace ZoneFloat.Services;

internal sealed class SettingsStore(string folder)
{
    public string FilePath { get; } = Path.Combine(folder, "settings.json");

    /// <summary>ZONEFLOAT_DATA redirects the settings folder, so a test run never touches the real profile.</summary>
    public static string DefaultFolder =>
        Environment.GetEnvironmentVariable("ZONEFLOAT_DATA") is { Length: > 0 } custom
            ? custom
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZoneFloat");

    /// <returns>The settings, plus a message for the user when the file could not be used.</returns>
    public (AppSettings Settings, string? Problem) Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return (AppSettings.CreateDefault(), null);
            var parsed = JsonSerializer.Deserialize(File.ReadAllText(FilePath), SettingsJson.Default.AppSettings)
                         ?? throw new JsonException("The file is empty.");
            return (parsed.Normalize(), null);
        }
        catch (JsonException)
        {
            var backup = Path.Combine(folder, $"settings.damaged-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            try
            {
                File.Copy(FilePath, backup, overwrite: true);
                return (AppSettings.CreateDefault(), $"Settings were damaged and have been reset. Backup: {backup}");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return (AppSettings.CreateDefault(), "Settings were damaged and have been reset.");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return (AppSettings.CreateDefault(), $"Settings could not be read: {e.Message}");
        }
    }

    /// <returns>Null on success, otherwise a message for the user.</returns>
    public string? Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, SettingsJson.Default.AppSettings));
            File.Move(temp, FilePath, overwrite: true);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"Settings could not be saved: {e.Message}";
        }
    }
}
