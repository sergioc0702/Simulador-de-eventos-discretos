using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class GlobalTableFormatTests
{
    [Fact]
    public async Task Saving_a_table_and_linking_a_source_are_undoable_and_round_trip()
    {
        var editor = new EditorDocument(ProjectFixture.Create());
        editor.SetTables([new GlobalTable("horario", [[0, 3], [5, 7]])]);
        editor.SetSourceTable("entrada", "horario");
        editor.Undo();
        Assert.Null(((SourceNodeDefinition)editor.Current.Network.Nodes[0]).Source.TableName);
        editor.Redo();
        Assert.Throws<ArgumentException>(() => editor.SetTables([]));
        using var stream = new MemoryStream();
        var codec = new JsonProjectCodec();
        await codec.WriteAsync(stream, editor.Current);
        stream.Position = 0;
        var saved = await codec.ReadAsync(stream);
        Assert.Equal("horario", ((SourceNodeDefinition)saved.Network.Nodes[0]).Source.TableName);
        Assert.Equal(7, saved.Network.FindTable("HORARIO").Read(2, 2));
        var json = System.Text.Json.Nodes.JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(15, (int)json["version"]!);
        json["version"] = 14;
        using var old = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Equal("$.tables", (await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(old))).JsonPath);
    }
}
