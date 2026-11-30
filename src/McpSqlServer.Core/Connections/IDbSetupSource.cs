namespace McpSqlServer.Core.Connections;

// The development database created by db/sqlserver.ps1, so its connection can be added without copying anything.
public interface IDbSetupSource
{
    Task<DbSetupValues?> ReadAsync(CancellationToken cancellationToken);
}