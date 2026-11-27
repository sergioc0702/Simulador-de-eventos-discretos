using Xunit;

namespace Simulador.Persistence.Tests;

internal sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows()) Skip = "Requires Windows file-sharing semantics.";
    }
}
