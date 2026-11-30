using System.Text.Json;
using System.Text.Json.Serialization;

using McpSqlServer.Core.Connections;

namespace McpSqlServer.Infrastructure.Connections;

// _reserved/connections.json: server, database and login in clear text, so the file is readable at a glance;
// the password only as protected by IPasswordProtector.
public sealed class JsonConnectionStore(string path) : IConnectionStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public async Task<IReadOnlyList<StoredConnection>> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        await using var stream = File.OpenRead(path);
        StoreFile? file;
        try
        {
            file = await JsonSerializer.DeserializeAsync<StoreFile>(stream, Options, cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new ConnectionException("The connection store is not valid JSON: fix or remove _reserved/connections.json.", ex);
        }

        if (file?.Connections is null || file.Connections.Any(IsIncomplete))
        {
            throw new ConnectionException("The connection store is incomplete: fix or remove _reserved/connections.json.");
        }

        return [.. file.Connections.Select(ToStored)];
    }

    public async Task SaveAsync(IReadOnlyList<StoredConnection> connections, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connections);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        // Write a temporary file and move it over the store, so a failure never leaves a half-written file.
        var temporary = path + ".tmp";
        await using (var stream = File.Create(temporary))
        {
            await JsonSerializer.SerializeAsync(stream, new StoreFile([.. connections.Select(ToEntry)]), Options, cancellationToken);
        }

        File.Move(temporary, path, overwrite: true);
    }

    // The JSON deserializer fills missing properties with null even when the type says otherwise.
    private static bool IsIncomplete(StoreEntry? entry) =>
        entry is null
        || string.IsNullOrEmpty(entry.Name)
        || string.IsNullOrEmpty(entry.Server)
        || string.IsNullOrEmpty(entry.Database)
        || string.IsNullOrEmpty(entry.Login)
        || string.IsNullOrEmpty(entry.Password);

    private static StoredConnection ToStored(StoreEntry entry) =>
        new(new ConnectionDefinition(entry.Name, entry.Server, entry.Database, entry.Login, entry.Profile), entry.Password);

    private static StoreEntry ToEntry(StoredConnection connection) =>
        new(connection.Definition.Name, connection.Definition.Server, connection.Definition.Database,
            connection.Definition.Login, connection.Definition.Profile, connection.ProtectedPassword);

    private sealed record StoreFile(IReadOnlyList<StoreEntry> Connections);

    private sealed record StoreEntry(string Name, string Server, string Database, string Login, ConnectionProfile Profile, string Password);
}