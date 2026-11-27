namespace Simulador.Persistence.Tests;

internal sealed class TestDirectory : IDisposable
{
    private readonly string _root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "TempProjects"));
    internal string PathName { get; }
    internal TestDirectory()
    {
        PathName = Path.GetFullPath(Path.Combine(_root, Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(PathName);
    }
    internal string File(string name = "project.sim.json") => Path.Combine(PathName, name);
    public void Dispose()
    {
        var resolved = Path.GetFullPath(PathName);
        if (!string.Equals(Path.GetDirectoryName(resolved), _root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing cleanup outside the test directory.");
        Directory.Delete(resolved, recursive: true);
    }
}
