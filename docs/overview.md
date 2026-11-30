# mcp-sqlserver — Overview

How the code works **now**. Keep it current: it is updated in the same pull request as the code it describes.
The target design is in `design.md`; the history of changes is in `changelog.md`.

## Status

No MCP tools yet: the connection store works, the server does not serve requests. Sections are added as features
are merged.

- `McpSqlServer.slnx` with the four projects of the architecture; references follow the dependency rule
  (`Host` → `Core`, `Infrastructure`; `Infrastructure` → `Core`; `Core` → nothing of ours).
- Without arguments `Host` only prints a message to stderr (stdout is reserved for the MCP protocol).
- Tests run on Microsoft.Testing.Platform (`global.json`), with xUnit v3. An architecture test checks that `Core`
  does not reference `Host`, `Infrastructure`, `Microsoft.Data.SqlClient` or the DPAPI package.

## Connection store

Run from the repository root by the maintainer (Windows only, because of DPAPI):

```powershell
dotnet run --project src/McpSqlServer.Host -- connections <command>
```

| Command | What it does |
|---|---|
| `add <name> --server <s> --database <d> --login <l> [--profile read-only\|full]` | asks for the password with hidden input |
| `add <name> --from-db-setup [--profile …]` | takes server (`127.0.0.1,<port>`), database, login and password from `_reserved/sqlserver.env`, written by `db/sqlserver.ps1 setup`: nothing to type |
| `edit <name> [--server …] [--database …] [--login …] [--profile …]` | asks for the password; empty keeps the stored one |
| `list` | name, server, database, profile; never login or password |
| `test <name>` | prints only `ok` or `error` (exit code 0 / 1) |
| `remove <name>` | removes the connection |

There is no command that shows a password. Errors name the connection only.

How it is built:

- `Core/Connections`: `ConnectionService` (the commands and their validation: names are `[A-Za-z0-9_-]{1,64}`,
  server, database and login required, profile read-only by default) and the interfaces it depends on:
  `IConnectionStore`, `IPasswordProtector`, `IConnectionTester`, `IDbSetupSource`. The password reaches
  `ConnectionService` in plain text, is protected at once and is unprotected only to test the connection.
- `Infrastructure/Connections`:
  - `JsonConnectionStore`: `_reserved/connections.json`, server, database, login and profile in clear text, the
    password protected; written to a temporary file and moved over the store, so a failure never leaves it
    half-written; invalid or incomplete files are rejected without echoing their content.
  - `DpapiPasswordProtector`: DPAPI, current Windows user, with an application-specific entropy; a value that
    cannot be decrypted (another machine or user) asks to set the password again.
  - `SqlConnectionStringFactory`: the only place that builds a connection string. Always `Encrypt=Mandatory`;
    `TrustServerCertificate` only when the host is `127.0.0.1` or `localhost`.
  - `SqlConnectionTester`: opens a connection; any `SqlException` becomes "error", with no details.
  - `EnvFileDbSetupSource`: reads `MSSQL_HOST_PORT`, `APP_DATABASE`, `APP_LOGIN`, `APP_PASSWORD` from
    `_reserved/sqlserver.env`.
- `Host`: `ConnectionsCommand` parses the arguments and prints the results; `ConsolePasswordPrompt` reads the
  password without echo (from a pipe when input is redirected).
