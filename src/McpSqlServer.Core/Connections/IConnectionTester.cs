namespace McpSqlServer.Core.Connections;

public interface IConnectionTester
{
    // Only success or failure: the reason could contain the server name or the login.
    Task<bool> CanConnectAsync(ConnectionDefinition connection, string password, CancellationToken cancellationToken);
}