using System.IO;
using System.Text.Json;

namespace Simulador.Desktop.Services;

internal sealed record WorkspacePreferences(bool Library, bool Model, bool Properties, bool ExplorerPinned, bool InspectorPinned)
{
    private static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Simulador", "workspace.json");

    internal static WorkspacePreferences? Load(string? path = null)
    {
        try { return JsonSerializer.Deserialize<WorkspacePreferences>(File.ReadAllText(path ?? DefaultPath)); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    internal void Save(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
}
