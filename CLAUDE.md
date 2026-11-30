# mcp-sqlserver

An MCP server that lets Claude work on SQL Server databases during development: explore the schema, query and
prepare data, read execution plans, and restore the database between tests. It is built for **development and
test databases only**, never production. Design and reasons: [docs/design.md](docs/design.md).

@docs/coding-rules.md

## Architecture

Four .NET 10 projects, each with one responsibility:

| Project | Responsibility |
|---|---|
| `McpSqlServer.Host` | startup, configuration, MCP tool registration (stdio transport). Glue only: no SQL, no logic |
| `McpSqlServer.Core` | the logic: security policy (allowed database, profiles, statement classification, destructive operations), query analysis with ScriptDom, execution, audit log. Depends only on interfaces |
| `McpSqlServer.Infrastructure` | concrete implementations: SQL Server (`Microsoft.Data.SqlClient`), connection store with DPAPI, audit log files, configuration |
| `McpSqlServer.Tests` | xUnit v3: pure unit tests of Core; integration tests with SQL Server in a container (Testcontainers) |

## Project rules

1. **Golden rule: no SQL statement reaches the database without going through the security policy.** There is
   one entry point in `Core` that classifies and decides; no tool executes SQL any other way.
2. **`Host` is glue:** every MCP tool is a thin class that validates input, calls `Core` and returns the result.
3. **`Core` knows nothing about the outside world:** no SqlClient, files or Windows APIs, only interfaces. This
   is what makes it testable everywhere.
4. **`Infrastructure` is the only place** with SqlClient, DPAPI and file access.
5. **Minimization limits live in one place** (max rows, max text length, max response size, plan summary):
   configuration with conservative defaults, never numbers scattered in the code.
6. **Safe error messages:** errors returned to the client are sanitized in one place; they never contain the
   server name, login or connection string.
7. **Fail closed:** a statement the parser cannot analyse, or of an unknown kind, is rejected, never executed.
8. **Audit log** in `_reserved/logs/` (ignored by git): query text can contain data.
9. **One process per client session, stdio only:** never turn the server into a shared HTTP service, never keep
   state in shared files. Different chats must be able to work on different databases at the same time.
10. Every change to the security policy comes with its cases in the policy test table.

## Build and test

```
dotnet build
dotnet test                                   # everything that can run here
dotnet test --filter "Category!=Integration"  # pure unit tests only
```

- Integration tests need Docker (they start their own SQL Server with Testcontainers).
- Windows-only tests (DPAPI) are skipped on other operating systems.
- The development database runs in a container: see `db/README.md`.

## Workflow

- `main` is protected: every change goes through a branch and a pull request, with green CI and one approval.
- Branches and commits only with the maintainer's explicit approval; the maintainer pushes and merges.
- Commit messages and pull request titles follow Conventional Commits (coding rule 29); enable the local check
  once per clone with `git config core.hooksPath .githooks`.
- Before proposing a commit, run Semgrep locally (Docker image) and fix what it finds: CI is the safety net,
  not the first check.
- Pull requests start as drafts; mark them ready for review when they are complete.
- Review comments: fix the code or explain why no change is needed, and **reply** in the conversation.
  - 🔴 *must fix*: never resolve these conversations yourself; the reviewer checks the fix and resolves them.
  - 🟡 *consider* and 🔵 *suggestion*: reply, fix if appropriate, then resolve the conversation.
- After approval, push only changes that answer the review: approval is not reset by new pushes, so it
  relies on this rule.
- Never write the GitHub bot mention (`@` followed by `claude`) in commits, pull requests or comments: it
  triggers the bot.
- `docs/overview.md` describes how the code works **now**; `docs/changelog.md` records what changed and why.
  Both are updated in the same pull request as the code. `docs/design.md` is the target design: update it when
  a decision changes.
- Never read `_reserved/`: it holds credentials and logs. Connection passwords are typed by the maintainer.
- Design history and work tracking live in the maintainer's workbench, loaded with the `/progetto` skill.
