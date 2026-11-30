namespace McpSqlServer.Core.Connections;

// Messages are shown in the terminal, where Claude can read them: they name the connection, never the server,
// the login or the password.
public sealed class ConnectionException : Exception
{
    public ConnectionException()
    {
    }

    public ConnectionException(string message)
        : base(message)
    {
    }

    public ConnectionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}