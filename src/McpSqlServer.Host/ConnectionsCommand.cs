using System.Globalization;

using McpSqlServer.Core.Connections;

namespace McpSqlServer.Host;

// `McpSqlServer.Host connections <command>`: run by the maintainer in a terminal. Glue only: parses the arguments,
// asks for the password and calls ConnectionService. There is no command that shows a password.
internal sealed class ConnectionsCommand(ConnectionService service)
{
    public const string Usage = """
        Usage: McpSqlServer.Host connections <command>

          add <name> --server <server> --database <database> --login <login> [--profile read-only|full]
              asks for the password (hidden)
          add <name> --from-db-setup [--profile read-only|full]
              the development database created by db/sqlserver.ps1 setup, nothing to type
          edit <name> [--server <s>] [--database <d>] [--login <l>] [--profile read-only|full]
              asks for the password (hidden); leave it empty to keep the current one
          list
          test <name>      prints only "ok" or "error"
          remove <name>

        The default profile is read-only.
        """;

    public async Task<int> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        if (args.Count == 0)
        {
            return UsageError("Missing command.");
        }

        var command = args[0];
        if (command == "list")
        {
            return await ListAsync(cancellationToken);
        }

        if (args.Count < 2)
        {
            return UsageError("Missing connection name.");
        }

        var name = args[1];
        if (!TryParseOptions(args.Skip(2).ToList(), out var options))
        {
            return UsageError("Options are written as --name value.");
        }

        return command switch
        {
            "add" => await AddAsync(name, options, cancellationToken),
            "edit" => await EditAsync(name, options, cancellationToken),
            "test" => await TestAsync(name, cancellationToken),
            "remove" => await RemoveAsync(name, cancellationToken),
            _ => UsageError($"Unknown command '{command}'."),
        };
    }

    private async Task<int> AddAsync(string name, Dictionary<string, string?> options, CancellationToken cancellationToken)
    {
        if (!TryGetProfile(options, ConnectionProfile.ReadOnly, out var profile))
        {
            return UsageError("The profile is read-only or full.");
        }

        if (options.ContainsKey("from-db-setup"))
        {
            await service.AddFromDbSetupAsync(name, profile!.Value, cancellationToken);
        }
        else
        {
            var definition = new ConnectionDefinition(
                name, Get(options, "server"), Get(options, "database"), Get(options, "login"), profile!.Value);
            await service.AddAsync(definition, ConsolePasswordPrompt.Read("Password: "), cancellationToken);
        }

        Console.WriteLine($"Connection '{name}' added ({ProfileText(profile.Value)}).");
        return 0;
    }

    private async Task<int> EditAsync(string name, Dictionary<string, string?> options, CancellationToken cancellationToken)
    {
        if (!TryGetProfile(options, null, out var profile))
        {
            return UsageError("The profile is read-only or full.");
        }

        var changes = new ConnectionChanges(
            options.GetValueOrDefault("server"), options.GetValueOrDefault("database"), options.GetValueOrDefault("login"), profile);
        var password = ConsolePasswordPrompt.Read("Password (empty to keep the current one): ");
        await service.EditAsync(name, changes, password, cancellationToken);

        Console.WriteLine($"Connection '{name}' updated.");
        return 0;
    }

    private async Task<int> ListAsync(CancellationToken cancellationToken)
    {
        var connections = await service.ListAsync(cancellationToken);
        if (connections.Count == 0)
        {
            Console.WriteLine("No connections.");
            return 0;
        }

        foreach (var c in connections)
        {
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{c.Name}\t{c.Server}\t{c.Database}\t{ProfileText(c.Profile)}"));
        }

        return 0;
    }

    private async Task<int> TestAsync(string name, CancellationToken cancellationToken)
    {
        var ok = await service.TestAsync(name, cancellationToken);
        Console.WriteLine(ok ? "ok" : "error");
        return ok ? 0 : 1;
    }

    private async Task<int> RemoveAsync(string name, CancellationToken cancellationToken)
    {
        await service.RemoveAsync(name, cancellationToken);
        Console.WriteLine($"Connection '{name}' removed.");
        return 0;
    }

    // "--server x --from-db-setup" → { server: x, from-db-setup: null }.
    private static bool TryParseOptions(List<string> args, out Dictionary<string, string?> options)
    {
        options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Count; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal))
            {
                return false;
            }

            var key = args[i][2..];
            var hasValue = i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
            options[key] = hasValue ? args[++i] : null;
        }

        return true;
    }

    private static string Get(Dictionary<string, string?> options, string key) => options.GetValueOrDefault(key) ?? string.Empty;

    private static bool TryGetProfile(Dictionary<string, string?> options, ConnectionProfile? fallback, out ConnectionProfile? profile)
    {
        profile = fallback;
        if (!options.TryGetValue("profile", out var value))
        {
            return true;
        }

        profile = value switch
        {
            "read-only" => ConnectionProfile.ReadOnly,
            "full" => ConnectionProfile.Full,
            _ => null,
        };
        return profile is not null;
    }

    private static string ProfileText(ConnectionProfile profile) => profile == ConnectionProfile.Full ? "full" : "read-only";

    private static int UsageError(string message)
    {
        Console.Error.WriteLine(message);
        Console.Error.WriteLine(Usage);
        return 2;
    }
}