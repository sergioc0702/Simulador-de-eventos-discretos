using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class JsonProjectStoreTests
{
    [Fact]
    public async Task Save_load_and_replace_leave_one_complete_file_and_no_temporaries()
    {
        using var directory = new TestDirectory();
        var store = new JsonProjectStore();
        var original = ProjectFixture.Create();
        await store.SaveAsync(directory.File(), original);
        Assert.Equal(original.Name, (await store.LoadAsync(directory.File())).Name);
        var updated = original with { Name = "Actualizado", Run = original.Run with { Seed = 999 } };
        await store.SaveAsync(directory.File(), updated);
        var loaded = await store.LoadAsync(directory.File());
        Assert.Equal(updated.Name, loaded.Name);
        Assert.Equal(999, loaded.Run.Seed);
        Assert.Single(Directory.GetFiles(directory.PathName));
        var bytes = await File.ReadAllBytesAsync(directory.File());
        await store.LoadAsync(directory.File());
        Assert.Equal(bytes, await File.ReadAllBytesAsync(directory.File()));
    }

    [Fact]
    public async Task Invalid_project_does_not_replace_existing_file()
    {
        using var directory = new TestDirectory();
        var store = new JsonProjectStore();
        await File.WriteAllTextAsync(directory.File(), "original bytes");
        await Assert.ThrowsAnyAsync<ArgumentException>(() => store.SaveAsync(directory.File(), ProjectFixture.Create() with { Name = "" }));
        Assert.Equal("original bytes", await File.ReadAllTextAsync(directory.File()));
        Assert.Single(Directory.GetFiles(directory.PathName));
    }

    [WindowsFact]
    public async Task Commit_failure_preserves_locked_destination_and_cleans_temporary()
    {
        // The target platform is Windows; deny delete-sharing to force the replace operation to fail.
        using var directory = new TestDirectory();
        await File.WriteAllTextAsync(directory.File(), "original bytes");
        using (var locked = new FileStream(directory.File(), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var error = await Record.ExceptionAsync(() => new JsonProjectStore().SaveAsync(directory.File(), ProjectFixture.Create()));
            Assert.True(error is IOException or UnauthorizedAccessException);
        }
        Assert.Equal("original bytes", await File.ReadAllTextAsync(directory.File()));
        Assert.Single(Directory.GetFiles(directory.PathName));
    }

    [Fact]
    public async Task Cancellation_before_save_preserves_destination_and_creates_no_file()
    {
        using var directory = new TestDirectory();
        var store = new JsonProjectStore();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.SaveAsync(directory.File(), ProjectFixture.Create(), cancellation.Token));
        Assert.Empty(Directory.GetFiles(directory.PathName));
        await File.WriteAllTextAsync(directory.File(), "original bytes");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.SaveAsync(directory.File(), ProjectFixture.Create(), cancellation.Token));
        Assert.Equal("original bytes", await File.ReadAllTextAsync(directory.File()));
    }

    [Fact]
    public async Task Io_errors_are_not_disguised_as_invalid_json()
    {
        using var directory = new TestDirectory();
        var store = new JsonProjectStore();
        await Assert.ThrowsAsync<FileNotFoundException>(() => store.LoadAsync(directory.File()));
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => store.SaveAsync(directory.File("missing/project.json"), ProjectFixture.Create()));
    }
}
