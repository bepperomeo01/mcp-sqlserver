namespace McpSqlServer.Core.Connections;

// Read-only is the default: the full profile must be declared explicitly when the connection is added.
public enum ConnectionProfile
{
    ReadOnly,
    Full,
}