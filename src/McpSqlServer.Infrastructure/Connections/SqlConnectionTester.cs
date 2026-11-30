using McpSqlServer.Core.Connections;

using Microsoft.Data.SqlClient;

namespace McpSqlServer.Infrastructure.Connections;

public sealed class SqlConnectionTester : IConnectionTester
{
    public async Task<bool> CanConnectAsync(ConnectionDefinition connection, string password, CancellationToken cancellationToken)
    {
        try
        {
            await using var sql = new SqlConnection(SqlConnectionStringFactory.Create(connection, password));
            await sql.OpenAsync(cancellationToken);
            return true;
        }
        catch (SqlException)
        {
            // The details (server, login, network) stay here on purpose: the caller only learns "it does not work".
            return false;
        }
    }
}