using System.IO;
using System.Text.Json;

namespace Simulador.Desktop.Services;

internal sealed record PersonalSettings(string Theme = "Light", int TextSize = 13, bool RememberLayout = true,
    bool Grid = true, string Speed = "Máxima", bool DarkSurround = false)
{
    private static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Simulador", "preferences.json");

    internal static PersonalSettings Load(string? path = null)
    {
        try
        {
            var value = JsonSerializer.Deserialize<PersonalSettings>(File.ReadAllText(path ?? DefaultPath));
            return value is { Theme: "Light" or "Dark" or "System", TextSize: 13 or 14 or 15, Speed: not null }
                ? value : new();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    internal bool Save(string? path = null)
    {
        path ??= DefaultPath;
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(this));
            File.Move(temp, path, true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
        finally
        {
            try { File.Delete(temp); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    internal bool IsDark
    {
        get
        {
            if (Theme != "System") return Theme == "Dark";
            try
            {
                return Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1) is 0;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            { return false; }
        }
    }
}
