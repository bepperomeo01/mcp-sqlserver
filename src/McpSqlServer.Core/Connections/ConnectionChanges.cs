namespace McpSqlServer.Core.Connections;

// What `connections edit` changes: null means "keep the current value".
public sealed record ConnectionChanges(
    string? Server = null,
    string? Database = null,
    string? Login = null,
    ConnectionProfile? Profile = null);