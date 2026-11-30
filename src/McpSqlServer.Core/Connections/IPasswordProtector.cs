namespace McpSqlServer.Core.Connections;

public interface IPasswordProtector
{
    string Protect(string password);

    string Unprotect(string protectedPassword);
}