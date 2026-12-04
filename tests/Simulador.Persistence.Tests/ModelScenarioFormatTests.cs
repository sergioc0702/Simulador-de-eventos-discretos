using System.Text;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ModelScenarioFormatTests
{
    [Fact]
    public async Task StoresVariantsWithTheProjectAndPreservesTheBaseValue()
    {
        var codec = new JsonProjectCodec();
        var editor = new EditorDocument(ProjectFixture.Create());
        editor.ExposeParameter("Tiempo", "a", ModelParameterField.ProcessingTime);
        editor.SaveVariant(null, new ModelScenario("Alternativa", new Dictionary<string, double> { ["Tiempo"] = 6.25 }));

        using var file = new MemoryStream();
        await codec.WriteAsync(file, editor.Current);
        Assert.Contains("\"version\": 7", Encoding.UTF8.GetString(file.ToArray()));
        file.Position = 0;
        var restored = await codec.ReadAsync(file);
        var variant = Assert.Single(restored.Variants);
        Assert.Equal("Alternativa", variant.Name);
        Assert.Equal(1.5, restored.GetParameterValue("Tiempo"));
        Assert.Equal(6.25, variant.Materialize(restored).GetParameterValue("Tiempo"));
    }
}
