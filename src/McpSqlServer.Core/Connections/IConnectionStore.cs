namespace McpSqlServer.Core.Connections;

public interface IConnectionStore
{
    Task<IReadOnlyList<StoredConnection>> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(IReadOnlyList<StoredConnection> connections, CancellationToken cancellationToken);
}