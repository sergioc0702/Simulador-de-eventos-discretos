using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ModelParameterFormatTests
{
    [Fact]
    public async Task ParameterDetailsRoundTrip()
    {
        var codec = new JsonProjectCodec();
        var editor = new EditorDocument(ProjectFixture.Create());
        editor.ExposeParameter("ciclo", "a", ModelParameterField.ProcessingTime);
        editor.UpdateParameter("ciclo", "Ciclo de empaque", "Tiempo nominal por pieza", "Empaque");
        using var file = new MemoryStream();
        await codec.WriteAsync(file, editor.Current);
        Assert.Contains("\"version\": 8", Encoding.UTF8.GetString(file.ToArray()));
        file.Position = 0;
        var restored = Assert.Single((await codec.ReadAsync(file)).Parameters);
        Assert.Equal("Ciclo de empaque", restored.Name);
        Assert.Equal("Empaque", restored.Group);
        Assert.Equal("Tiempo nominal por pieza", restored.Description);
    }

    [Fact]
    public async Task NamedBindingAndValueRoundTripAndOlderProjectsHaveNoParameters()
    {
        var codec = new JsonProjectCodec();
        using var oldFile = new MemoryStream(Encoding.UTF8.GetBytes(ProjectFixture.Json));
        Assert.Empty((await codec.ReadAsync(oldFile)).Parameters);
        var editor = new EditorDocument(ProjectFixture.Create());
        editor.ExposeParameter("ciclo", "a", ModelParameterField.ProcessingTime);
        editor.SetParameterValue("ciclo", 3.25);

        using var file = new MemoryStream();
        await codec.WriteAsync(file, editor.Current);
        Assert.Contains("\"version\": 6", Encoding.UTF8.GetString(file.ToArray()));
        file.Position = 0;
        var restored = await codec.ReadAsync(file);
        Assert.Equal(editor.Current.Parameters, restored.Parameters);
        Assert.Equal(3.25, restored.GetParameterValue("ciclo"));
    }

    [Theory]
    [InlineData("older-version")]
    [InlineData("missing-element")]
    [InlineData("duplicate-name")]
    public async Task InvalidParameterDefinitionsAreRejected(string mutation)
    {
        var codec = new JsonProjectCodec();
        var editor = new EditorDocument(ProjectFixture.Create());
        editor.ExposeParameter("ciclo", "a", ModelParameterField.ProcessingTime);
        using var valid = new MemoryStream();
        await codec.WriteAsync(valid, editor.Current);
        var json = JsonNode.Parse(valid.ToArray())!;
        var parameters = json["parameters"]!.AsArray();
        switch (mutation)
        {
            case "older-version": json["version"] = 5; break;
            case "missing-element": parameters[0]!["nodeId"] = "inexistente"; break;
            case "duplicate-name":
                parameters.Add(new JsonObject { ["name"] = "CICLO", ["nodeId"] = "b", ["field"] = "processingTime" });
                break;
        }
        using var invalid = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(invalid));
        Assert.Equal(ProjectFormatError.InvalidProject, error.Error);
    }
}
