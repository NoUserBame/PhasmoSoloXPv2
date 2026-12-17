using System.Text.Json;
using System.IO;

namespace PhasmoSoloXP.App;

internal sealed record AppSettings(bool VoiceEnabled = false, int VoiceVolume = 80, int VoiceRate = 0,
    double OverlayOpacity = 0.9);

internal static class AppData
{
    private static readonly string DirectoryPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PhasmoSoloXP");

    public static string SettingsPath => Path.Combine(DirectoryPath, "settings.json");
    public static string HistoryPath => Path.Combine(DirectoryPath, "contracts.json");
    public static string LogPath => Path.Combine(DirectoryPath, "errors.log");

    public static async Task<AppSettings> LoadSettingsAsync()
    {
        if (!File.Exists(SettingsPath))
            return new AppSettings();
        await using var stream = File.OpenRead(SettingsPath);
        return await JsonSerializer.DeserializeAsync<AppSettings>(stream) ?? new AppSettings();
    }

    public static async Task SaveSettingsAsync(AppSettings settings)
    {
        Directory.CreateDirectory(DirectoryPath);
        await using var stream = File.Create(SettingsPath);
        await JsonSerializer.SerializeAsync(stream, settings, new JsonSerializerOptions { WriteIndented = true });
    }

    public static void Log(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            File.AppendAllText(LogPath, $"[{DateTimeOffset.Now:O}] {exception}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // The original error is surfaced by the calling UI.
        }
        catch (UnauthorizedAccessException)
        {
            // The original error is surfaced by the calling UI.
        }
    }
}
