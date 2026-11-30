using McpSqlServer.Core.Connections;
using McpSqlServer.Host;
using McpSqlServer.Infrastructure.Connections;

if (args.Length > 0 && args[0] == "connections")
{
    // DPAPI binds the passwords to this Windows user: there is no equivalent elsewhere yet.
    if (!OperatingSystem.IsWindows())
    {
        await Console.Error.WriteLineAsync("The connection store needs Windows (DPAPI).");
        return 1;
    }

    using var cancellation = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancellation.Cancel();
    };

    // Paths are relative to the repository root, where the maintainer runs the command and Claude Code starts the server.
    var reserved = Path.Combine(Environment.CurrentDirectory, "_reserved");
    var service = new ConnectionService(
        new JsonConnectionStore(Path.Combine(reserved, "connections.json")),
        new DpapiPasswordProtector(),
        new SqlConnectionTester(),
        new EnvFileDbSetupSource(Path.Combine(reserved, "sqlserver.env")));

    try
    {
        return await new ConnectionsCommand(service).RunAsync(args[1..], cancellation.Token);
    }
    catch (ConnectionException ex)
    {
        await Console.Error.WriteLineAsync(ex.Message);
        return 1;
    }
    catch (OperationCanceledException)
    {
        // Ctrl+C: nothing was saved (the store is written in one step, at the end).
        await Console.Error.WriteLineAsync("Cancelled.");
        return 130;
    }
}

// The MCP tools arrive with the next pull requests. Stdout is reserved for the MCP protocol (stdio transport),
// so even this message goes to stderr.
await Console.Error.WriteLineAsync("McpSqlServer: no tools registered yet. Connection store: McpSqlServer.Host connections");
return 0;