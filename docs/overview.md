# mcp-sqlserver — Overview

How the code works **now**. Keep it current: it is updated in the same pull request as the code it describes.
The target design is in `design.md`; the history of changes is in `changelog.md`.

## Status

Skeleton only: no MCP tools yet. Sections are added as features are merged.

- `McpSqlServer.slnx` with the four projects of the architecture; references follow the dependency rule
  (`Host` → `Core`, `Infrastructure`; `Infrastructure` → `Core`; `Core` → nothing of ours).
- `Host` only prints a message to stderr (stdout is reserved for the MCP protocol).
- `Tests` holds an architecture test: `Core` must not reference `Host`, `Infrastructure` or
  `Microsoft.Data.SqlClient`.
- Tests run on Microsoft.Testing.Platform (`global.json`), with xUnit v3.
