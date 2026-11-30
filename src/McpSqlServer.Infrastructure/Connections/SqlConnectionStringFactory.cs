using McpSqlServer.Core.Connections;

using Microsoft.Data.SqlClient;

namespace McpSqlServer.Infrastructure.Connections;

// The only place that builds a connection string. The result holds the password: it is passed to SqlConnection and
// never written anywhere.
public static class SqlConnectionStringFactory
{
    private static readonly string[] LocalHosts = ["127.0.0.1", "localhost"];

    public static string Create(ConnectionDefinition connection, string password)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var builder = new SqlConnectionStringBuilder
        {
            DataSource = connection.Server,
            InitialCatalog = connection.Database,
            UserID = connection.Login,
            Password = password,
            Encrypt = SqlConnectionEncryptOption.Mandatory,
            // A self-signed certificate is accepted only on this machine (the development container).
            TrustServerCertificate = IsLocal(connection.Server),
            ApplicationName = "mcp-sqlserver",
            ConnectTimeout = 15,
        };
        return builder.ConnectionString;
    }

    // "127.0.0.1,1436", "localhost\SQLEXPRESS" and "tcp:localhost" are local; "localhost.example.com" is not.
    public static bool IsLocal(string server)
    {
        ArgumentNullException.ThrowIfNull(server);
        var host = server.Trim();
        if (host.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
        {
            host = host[4..];
        }

        host = host.Split(',', '\\')[0].Trim();
        return LocalHosts.Contains(host, StringComparer.OrdinalIgnoreCase);
    }
}