namespace McpSqlServer.Core.Connections;

public sealed record DbSetupValues(string Server, string Database, string Login, string Password)
{
    // The generated ToString would print the password: a record ends up in logs and messages too easily.
    public override string ToString() => $"{nameof(DbSetupValues)} {{ Database = {Database} }}";
}