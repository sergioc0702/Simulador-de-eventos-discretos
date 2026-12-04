using Simulador.Application;
using Simulador.Infrastructure.Projects;

namespace Simulador.Desktop.Tests;

internal static class TestServices
{
    internal static ProjectService Projects() => new(new JsonProjectStore());
}
