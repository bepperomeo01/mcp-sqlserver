namespace McpSqlServer.Core.Connections;

// Everything about a connection except the password, which never travels with it.
public sealed record ConnectionDefinition(
    string Name,
    string Server,
    string Database,
    string Login,
    ConnectionProfile Profile);