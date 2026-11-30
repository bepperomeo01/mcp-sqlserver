using System.Text.RegularExpressions;

namespace McpSqlServer.Core.Connections;

// The connection commands. Passwords come in as plain text from the maintainer, are protected at once and are
// never returned: there is deliberately no operation that reveals a stored password.
public sealed partial class ConnectionService(
    IConnectionStore store,
    IPasswordProtector protector,
    IConnectionTester tester,
    IDbSetupSource dbSetup)
{
    public async Task AddAsync(ConnectionDefinition connection, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        Validate(connection);
        RequirePassword(password);

        var connections = await store.LoadAsync(cancellationToken);
        if (Find(connections, connection.Name) is not null)
        {
            throw new ConnectionException($"Connection '{connection.Name}' already exists: use edit to change it.");
        }

        await store.SaveAsync([.. connections, new StoredConnection(connection, protector.Protect(password))], cancellationToken);
    }

    public async Task AddFromDbSetupAsync(string name, ConnectionProfile profile, CancellationToken cancellationToken)
    {
        var setup = await dbSetup.ReadAsync(cancellationToken)
            ?? throw new ConnectionException("The development database is not set up: run db/sqlserver.ps1 setup first.");

        await AddAsync(new ConnectionDefinition(name, setup.Server, setup.Database, setup.Login, profile), setup.Password, cancellationToken);
    }

    // An empty or null password keeps the stored one.
    public async Task EditAsync(string name, ConnectionChanges changes, string? password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(changes);

        var connections = await store.LoadAsync(cancellationToken);
        var current = Find(connections, name) ?? throw NotFound(name);

        var definition = current.Definition with
        {
            Server = changes.Server ?? current.Definition.Server,
            Database = changes.Database ?? current.Definition.Database,
            Login = changes.Login ?? current.Definition.Login,
            Profile = changes.Profile ?? current.Definition.Profile,
        };
        Validate(definition);

        var protectedPassword = string.IsNullOrEmpty(password) ? current.ProtectedPassword : protector.Protect(password);
        var updated = new StoredConnection(definition, protectedPassword);

        await store.SaveAsync([.. connections.Select(c => c == current ? updated : c)], cancellationToken);
    }

    public async Task<IReadOnlyList<ConnectionDefinition>> ListAsync(CancellationToken cancellationToken)
    {
        var connections = await store.LoadAsync(cancellationToken);
        return [.. connections.Select(c => c.Definition).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)];
    }

    public async Task<bool> TestAsync(string name, CancellationToken cancellationToken)
    {
        var connections = await store.LoadAsync(cancellationToken);
        var connection = Find(connections, name) ?? throw NotFound(name);

        return await tester.CanConnectAsync(connection.Definition, protector.Unprotect(connection.ProtectedPassword), cancellationToken);
    }

    public async Task RemoveAsync(string name, CancellationToken cancellationToken)
    {
        var connections = await store.LoadAsync(cancellationToken);
        var connection = Find(connections, name) ?? throw NotFound(name);

        await store.SaveAsync([.. connections.Where(c => c != connection)], cancellationToken);
    }

    private static StoredConnection? Find(IReadOnlyList<StoredConnection> connections, string name) =>
        connections.FirstOrDefault(c => string.Equals(c.Definition.Name, name, StringComparison.OrdinalIgnoreCase));

    private static ConnectionException NotFound(string name) => new($"Connection '{name}' does not exist.");

    private static void Validate(ConnectionDefinition connection)
    {
        if (!NamePattern().IsMatch(connection.Name))
        {
            throw new ConnectionException("A connection name uses only letters, digits, '-' and '_' (at most 64).");
        }

        if (string.IsNullOrWhiteSpace(connection.Server)
            || string.IsNullOrWhiteSpace(connection.Database)
            || string.IsNullOrWhiteSpace(connection.Login))
        {
            throw new ConnectionException($"Connection '{connection.Name}' needs a server, a database and a login.");
        }

        if (!Enum.IsDefined(connection.Profile))
        {
            throw new ConnectionException($"Connection '{connection.Name}' has an unknown profile.");
        }
    }

    private static void RequirePassword(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new ConnectionException("The password cannot be empty.");
        }
    }

    // The name ends up in .mcp.json and on the command line: keep it to a safe, predictable alphabet.
    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex NamePattern();
}