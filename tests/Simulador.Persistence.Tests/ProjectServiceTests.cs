using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ProjectServiceTests
{
    [Fact]
    public void Store_dependency_cannot_be_null()
    {
        Assert.Throws<ArgumentNullException>(() => new ProjectService(null!));
    }
}
