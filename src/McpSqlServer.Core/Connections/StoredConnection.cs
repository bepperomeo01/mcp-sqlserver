namespace McpSqlServer.Core.Connections;

// The form kept in the connection store: the password is only ever held protected (encrypted).
public sealed record StoredConnection(ConnectionDefinition Definition, string ProtectedPassword);