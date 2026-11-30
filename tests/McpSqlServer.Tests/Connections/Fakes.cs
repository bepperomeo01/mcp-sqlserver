using McpSqlServer.Core.Connections;

namespace McpSqlServer.Tests.Connections;

internal sealed class InMemoryConnectionStore : IConnectionStore
{
    public List<StoredConnection> Connections { get; } = [];

    public Task<IReadOnlyList<StoredConnection>> LoadAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<StoredConnection>>([.. Connections]);

    public Task SaveAsync(IReadOnlyList<StoredConnection> connections, CancellationToken cancellationToken)
    {
        Connections.Clear();
        Connections.AddRange(connections);
        return Task.CompletedTask;
    }
}

// Reversible and recognisable, so tests can tell a protected value from a plain one.
internal sealed class FakePasswordProtector : IPasswordProtector
{
    public string Protect(string password) => "protected:" + new string([.. password.Reverse()]);

    public string Unprotect(string protectedPassword) => new([.. protectedPassword["protected:".Length..].Reverse()]);
}

internal sealed class FakeConnectionTester(bool result) : IConnectionTester
{
    public string? LastPassword { get; private set; }

    public Task<bool> CanConnectAsync(ConnectionDefinition connection, string password, CancellationToken cancellationToken)
    {
        LastPassword = password;
        return Task.FromResult(result);
    }
}

internal sealed class FakeDbSetupSource(DbSetupValues? values) : IDbSetupSource
{
    public Task<DbSetupValues?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(values);
}