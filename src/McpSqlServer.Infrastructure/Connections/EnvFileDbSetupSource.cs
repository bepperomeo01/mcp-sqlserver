using McpSqlServer.Core.Connections;

namespace McpSqlServer.Infrastructure.Connections;

// Reads _reserved/sqlserver.env written by db/sqlserver.ps1 setup. The container listens on 127.0.0.1 only.
public sealed class EnvFileDbSetupSource(string path) : IDbSetupSource
{
    public async Task<DbSetupValues?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in await File.ReadAllLinesAsync(path, cancellationToken))
        {
            var separator = line.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0 && !line.TrimStart().StartsWith('#'))
            {
                values[line[..separator].Trim()] = line[(separator + 1)..];
            }
        }

        if (!values.TryGetValue("MSSQL_HOST_PORT", out var port)
            || !values.TryGetValue("APP_DATABASE", out var database)
            || !values.TryGetValue("APP_LOGIN", out var login)
            || !values.TryGetValue("APP_PASSWORD", out var password))
        {
            throw new ConnectionException("The development database settings are incomplete: run db/sqlserver.ps1 setup again.");
        }

        return new DbSetupValues($"127.0.0.1,{port.Trim()}", database.Trim(), login.Trim(), password);
    }
}