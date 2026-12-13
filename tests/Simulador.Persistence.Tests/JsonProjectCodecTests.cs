using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Application.Execution;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class JsonProjectCodecTests
{
    [Fact]
    public async Task MinimalLineKeepsItsResultsAcrossSupportedVersions()
    {
        var codec = new JsonProjectCodec();
        var line = JsonNode.Parse("""
        {"format":"simulador-project","version":1,"name":"Línea mínima",
         "run":{"horizon":20,"seed":42,"maxEventsAtSameTime":1000000,"maxTransfersAtSameTime":1000000},
         "nodes":[{"id":"a","kind":"source","source":{"firstArrivalTime":0,"arrivalInterval":2,"count":4,"priority":0},
         "routing":{"rule":"fixed","routes":[{"targetId":"b","weight":1}]}},{"id":"b","kind":"sink"}]}
        """)!;
        for (int version = 1; version <= 34; version++)
        {
            line["version"] = version;
            if (version == 3) line["nodes"]![0]!["source"]!["arrivalInterval"] = JsonNode.Parse("""{"type":"constant","value":2}""");
            if (version == 2) line["layout"] = JsonNode.Parse("""[{"nodeId":"a","x":1,"y":1},{"nodeId":"b","x":6,"y":1}]""");
            using var input = new MemoryStream(Encoding.UTF8.GetBytes(line.ToJsonString()));
            if (version == 34)
            {
                await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(input));
                continue;
            }
            var project = await codec.ReadAsync(input);
            using var output = new MemoryStream();
            await codec.WriteAsync(output, project);
            output.Position = 0;
            var restored = await codec.ReadAsync(output);
            Assert.Equal(project.Run, restored.Run);
            var run = new Simulador.Engine.NetworkRun(restored.Network);
            run.StartRecording();
            run.RunUntil(20);
            Assert.Equal(new double[] { 0, 2, 4, 6 }, run.Recording!.Completions.Select(x => x.Completed));
        }
    }

    [Fact]
    public async Task ProjectAndNodeUnitsRoundTripWithoutChangingSeconds()
    {
        var source = ProjectFixture.Create(RoutingRule.Fixed);
        var project = source with
        {
            Run = source.Run with { TimeUnit = DurationUnit.Hours, ClockAsDuration = true },
            Network = new NetworkDefinition(source.Network.Nodes.Select(n => n with { TimeUnit = DurationUnit.Minutes }).ToArray())
        };
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(project.Run, loaded.Run);
        Assert.All(loaded.Network.Nodes, n => Assert.Equal(DurationUnit.Minutes, n.TimeUnit));
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(30, json["version"]!.GetValue<int>());
        json["version"] = 29;
        using var invalid = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        await Assert.ThrowsAsync<ProjectFormatException>(async () => await codec.ReadAsync(invalid));
    }

    [Fact]
    public async Task TabbedDashboardReadsChartsAndProtectsLegacyVersions()
    {
        var original = ProjectFixture.Create(RoutingRule.Fixed);
        var id = original.Network.Nodes.OfType<SinkNodeDefinition>().First().Id;
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, original);
        var json = JsonNode.Parse(stream.ToArray())!;
        json["version"] = 31;
        json["dashboard"] = JsonNode.Parse("""
            {"tabs":["Uno","Dos"],"pins":[],"cards":[
             {"nodeId":"sink","metric":"Count","title":"Recibidas","missing":false,"tab":"Uno","chart":"line","height":125},
             {"nodeId":"sink","metric":"Count","title":"Salidas","missing":false,"tab":"Dos"}]}
            """);
        foreach (var card in json["dashboard"]!["cards"]!.AsArray()) card!["nodeId"] = id;
        async Task<SimulationProject> Read()
        {
            using var input = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
            return await codec.ReadAsync(input);
        }
        var loaded = await Read();
        Assert.Equal(2, loaded.Dashboard.Cards.Count);
        using var output = new MemoryStream();
        await codec.WriteAsync(output, loaded);
        var saved = JsonNode.Parse(output.ToArray())!;
        Assert.Equal("line", saved["dashboard"]!["cards"]![0]!["chart"]!.GetValue<string>());
        Assert.Equal(125, saved["dashboard"]!["cards"]![0]!["height"]!.GetValue<int>());
        json["version"] = 30;
        await Assert.ThrowsAsync<ProjectFormatException>(Read);
        json["version"] = 31;
        json["dashboard"]!["cards"]![0]!["chart"] = "ring";
        await Assert.ThrowsAsync<ProjectFormatException>(Read);
    }

    [Fact]
    public async Task DashboardRoundTripPreservesPinsAndDisconnectsDeletedNodes()
    {
        var editor = new Simulador.Application.Editing.EditorDocument(ProjectFixture.Create(RoutingRule.Fixed));
        var id = editor.Current.Network.Nodes.OfType<SinkNodeDefinition>().First().Id;
        editor.SetDashboard(new([new(id, "Rate", "Producción")], [id]));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, editor.Current);
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(id, Assert.Single(loaded.Dashboard.Pins));
        Assert.Equal("Producción", Assert.Single(loaded.Dashboard.Cards).Title);
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(29, json["version"]!.GetValue<int>());
        json["version"] = 28;
        using var invalid = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        await Assert.ThrowsAsync<ProjectFormatException>(async () => await codec.ReadAsync(invalid));
        editor.RemoveNodes([id]);
        Assert.True(editor.Current.Dashboard.Cards[0].Missing);
        Assert.Empty(editor.Current.Dashboard.Pins);
        editor.Undo();
        Assert.False(editor.Current.Dashboard.Cards[0].Missing);
        Assert.Equal(id, Assert.Single(editor.Current.Dashboard.Pins));
        editor.Redo();
        Assert.True(editor.Current.Dashboard.Cards[0].Missing);
    }

    [Theory]
    [InlineData(RoutingRule.Fixed)]
    [InlineData(RoutingRule.RoundRobin)]
    [InlineData(RoutingRule.ShortestQueue)]
    [InlineData(RoutingRule.Weighted)]
    public async Task Round_trip_preserves_all_parameters_order_and_seeded_results(RoutingRule rule)
    {
        var original = ProjectFixture.Create(rule);
        var codec = new JsonProjectCodec();
        using var buffer = new MemoryStream();
        await codec.WriteAsync(buffer, original);
        Assert.True(buffer.CanWrite);
        var firstBytes = buffer.ToArray();
        var json = Encoding.UTF8.GetString(firstBytes);
        Assert.Contains("\"version\": 5", json);
        Assert.DoesNotContain("$type", json);
        Assert.DoesNotContain("statistics", json);
        buffer.Position = 0;
        var loaded = await codec.ReadAsync(buffer);
        Assert.True(buffer.CanRead);
        Assert.Equal(original.Name, loaded.Name);
        Assert.Equal(original.Run, loaded.Run);
        Assert.Equal(original.Network.Nodes.Select(node => node.Id), loaded.Network.Nodes.Select(node => node.Id));
        using var second = new MemoryStream();
        await codec.WriteAsync(second, loaded);
        Assert.Equal(firstBytes, second.ToArray());

        var runner = new ProjectRunner();
        var control = (await runner.RunAsync(original)).Snapshot;
        var restored = (await runner.RunAsync(loaded)).Snapshot;
        Assert.Equal(control.Statistics, restored.Statistics);
        Assert.Equal(control.Nodes, restored.Nodes);
    }

    [Fact]
    public async Task Version_one_file_is_independent_of_property_order_and_accepts_utf8_bom()
    {
        var reversed = new JsonObject();
        foreach (var property in JsonNode.Parse(ProjectFixture.Json)!.AsObject().Reverse())
            reversed[property.Key] = property.Value!.DeepClone();
        var data = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(reversed.ToJsonString())).ToArray();
        using var stream = new MemoryStream(data);
        var project = await new JsonProjectCodec().ReadAsync(stream);
        Assert.Equal("Prueba", project.Name);
        Assert.Equal(4, ((SourceNodeDefinition)project.Network.Nodes[0]).Source.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{")]
    [InlineData("{\"format\":\"simulador-project\",\"version\":1,\"version\":1}")]
    public async Task Malformed_or_duplicate_json_is_rejected(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(ProjectFormatError.InvalidJson, error.Error);
    }

    [Theory]
    [InlineData("future-version", ProjectFormatError.UnsupportedVersion)]
    [InlineData("wrong-format", ProjectFormatError.InvalidProject)]
    [InlineData("unknown-field", ProjectFormatError.InvalidJson)]
    [InlineData("missing-name", ProjectFormatError.InvalidJson)]
    [InlineData("null-name", ProjectFormatError.InvalidJson)]
    [InlineData("unknown-kind", ProjectFormatError.InvalidJson)]
    [InlineData("numeric-enum", ProjectFormatError.InvalidJson)]
    [InlineData("missing-target", ProjectFormatError.InvalidProject)]
    [InlineData("negative-horizon", ProjectFormatError.InvalidProject)]
    [InlineData("null-node", ProjectFormatError.InvalidProject)]
    [InlineData("null-route", ProjectFormatError.InvalidProject)]
    [InlineData("incompatible-config", ProjectFormatError.InvalidProject)]
    public async Task Invalid_documents_are_diagnosed_without_returning_partial_project(string mutation, ProjectFormatError expected)
    {
        var root = JsonNode.Parse(ProjectFixture.Json)!;
        switch (mutation)
        {
            case "future-version": root["version"] = 99; break;
            case "wrong-format": root["format"] = "other-app"; break;
            case "unknown-field": root["surprise"] = true; break;
            case "missing-name": root.AsObject().Remove("name"); break;
            case "null-name": root["name"] = null; break;
            case "unknown-kind": root["nodes"]![0]!["kind"] = "script"; break;
            case "numeric-enum": root["nodes"]![0]!["routing"]!["rule"] = 0; break;
            case "missing-target": root["nodes"]![0]!["routing"]!["routes"]![0]!["targetId"] = "missing"; break;
            case "negative-horizon": root["run"]!["horizon"] = -1; break;
            case "null-node": root["nodes"]![0] = null; break;
            case "null-route": root["nodes"]![0]!["routing"]!["routes"]![0] = null; break;
            case "incompatible-config": root["nodes"]![0]!["processor"] = new JsonObject { ["processingTime"] = 1 }; break;
        }
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public async Task Cancelled_codec_does_not_consume_or_write_stream()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ProjectFixture.Json));
        var codec = new JsonProjectCodec();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => codec.ReadAsync(stream, cancellation.Token));
        Assert.Equal(0, stream.Position);
        using var output = new MemoryStream();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => codec.WriteAsync(output, ProjectFixture.Create(), cancellation.Token));
        Assert.Equal(0, output.Length);
    }

    [Fact]
    public async Task Large_project_has_no_object_count_limit()
    {
        var nodes = new List<FlowNodeDefinition>
        {
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 1), RoutingDefinition.To("q0"))
        };
        for (var i = 0; i < 2000; i++)
            nodes.Add(new QueueNodeDefinition($"q{i}", new QueueDefinition(1), RoutingDefinition.To(i == 1999 ? "out" : $"q{i + 1}")));
        nodes.Add(new SinkNodeDefinition("out"));
        var original = new SimulationProject("Grande", new NetworkDefinition(nodes.ToArray()), new RunSettings(1));
        using var stream = new MemoryStream();
        var codec = new JsonProjectCodec();
        await codec.WriteAsync(stream, original);
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(2002, loaded.Network.Nodes.Count);
        var result = await new ProjectRunner().RunAsync(loaded);
        Assert.Equal(1, result.Snapshot.CompletedCount);
    }

    [Theory]
    [InlineData("kind")]
    [InlineData("rule")]
    [InlineData("discipline")]
    public async Task Combined_enum_names_are_not_valid_version_one_literals(string field)
    {
        var root = JsonNode.Parse(ProjectFixture.Json)!;
        var node = root["nodes"]![0]!;
        if (field == "kind") node["kind"] = "source, source";
        if (field == "rule") node["routing"]!["rule"] = "fixed, roundRobin";
        if (field == "discipline")
        {
            node["kind"] = "queue";
            node.AsObject().Remove("source");
            node["queue"] = new JsonObject { ["capacity"] = 1, ["discipline"] = "fifo, priority" };
        }
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(ProjectFormatError.InvalidJson, error.Error);
    }

    [Theory]
    [InlineData("missing-count")]
    [InlineData("null-routes")]
    [InlineData("unknown-source-field")]
    [InlineData("duplicate-count")]
    public async Task Nested_shape_errors_are_rejected(string mutation)
    {
        var root = JsonNode.Parse(ProjectFixture.Json)!;
        if (mutation == "missing-count") root["nodes"]![0]!["source"]!.AsObject().Remove("count");
        if (mutation == "null-routes") root["nodes"]![0]!["routing"]!["routes"] = null;
        if (mutation == "unknown-source-field") root["nodes"]![0]!["source"]!["typo"] = true;
        var json = root.ToJsonString();
        if (mutation == "duplicate-count") json = json.Replace("\"count\":4", "\"count\":4,\"count\":5", StringComparison.Ordinal);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(ProjectFormatError.InvalidJson, error.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stream_io_errors_are_preserved_and_caller_stream_remains_open(bool writing)
    {
        var failure = new IOException("Controlled I/O failure");
        using var stream = new ProbeStream(Encoding.UTF8.GetBytes(ProjectFixture.Json))
        {
            ReadFailure = writing ? null : failure,
            WriteFailure = writing ? failure : null
        };
        var codec = new JsonProjectCodec();
        var error = writing
            ? await Record.ExceptionAsync(() => codec.WriteAsync(stream, ProjectFixture.Create()))
            : await Record.ExceptionAsync(() => codec.ReadAsync(stream));
        Assert.Same(failure, error);
        Assert.False(stream.Disposed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancellation_during_actual_io_is_observed_and_stream_remains_open(bool writing)
    {
        using var cancellation = new CancellationTokenSource();
        using var stream = new ProbeStream(Encoding.UTF8.GetBytes(ProjectFixture.Json))
        {
            AfterRead = writing ? null : cancellation.Cancel,
            AfterWrite = writing ? cancellation.Cancel : null
        };
        var codec = new JsonProjectCodec();
        if (writing)
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => codec.WriteAsync(stream, ProjectFixture.Create(), cancellation.Token));
        else
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => codec.ReadAsync(stream, cancellation.Token));
        Assert.False(stream.Disposed);
    }
}
