using McpSqlServer.Core.Connections;
using McpSqlServer.Infrastructure.Connections;

using Microsoft.Data.SqlClient;

namespace McpSqlServer.Tests.Connections;

public sealed class JsonConnectionStoreTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("mcp-sqlserver-tests-");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string StorePath => Path.Combine(_folder.FullName, "nested", "connections.json");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public async Task Load_WithoutFileReturnsNoConnections()
    {
        Assert.Empty(await new JsonConnectionStore(StorePath).LoadAsync(Token));
    }

    [Fact]
    public async Task SaveThenLoad_RoundTripsEveryField()
    {
        var connection = new StoredConnection(
            new ConnectionDefinition("dev", "127.0.0.1,1436", "db", "app", ConnectionProfile.Full), "cHJvdGVjdGVk");
        var store = new JsonConnectionStore(StorePath);

        await store.SaveAsync([connection], Token);

        Assert.Equal(connection, Assert.Single(await store.LoadAsync(Token)));
        Assert.False(File.Exists(StorePath + ".tmp"));
    }

    [Fact]
    public async Task Load_RejectsInvalidJsonWithoutLeakingItsContent()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
        await File.WriteAllTextAsync(StorePath, "{ \"connections\": [ { \"server\": \"secret-host\"", Token);

        var error = await Assert.ThrowsAsync<ConnectionException>(() => new JsonConnectionStore(StorePath).LoadAsync(Token));

        Assert.DoesNotContain("secret-host", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Load_RejectsAnEntryWithMissingFields()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
        await File.WriteAllTextAsync(StorePath, """{ "connections": [ { "name": "dev" } ] }""", Token);

        await Assert.ThrowsAsync<ConnectionException>(() => new JsonConnectionStore(StorePath).LoadAsync(Token));
    }
}