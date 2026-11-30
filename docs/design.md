# mcp-sqlserver — Design

The target design: what to build and why. `overview.md` describes what is already built.

## Purpose

An MCP server that gives Claude access to SQL Server during development. Two use cases:

1. **Testing**, together with Playwright: the browser shows the page, SQL Server shows what was really saved.
   Flow: prepare test data → run the flow on the page → check the saved record → restore the database.
2. **Bug analysis on customer data**: the maintainer extracts the relevant data, **removes sensitive data**, and
   loads it into a development database; Claude then analyses it. This needs **full access** (load data,
   helper tables, analysis queries, fixes and retries).

It is designed as if it were used for professional work, even when it is not.

## Guiding principles

- **Data minimization:** access only the data needed; the less data travels, the better. Every tool returns
  only what is needed.
- **The boundary is *where*, not *what*:** full access on development and test databases (including sanitized
  customer data); **never** production or customer databases, not even read-only. Data reaches development
  only after the maintainer has extracted and sanitized it.
- **Credentials never reach Claude:** the server is the only way to the database, so its protections cannot be
  bypassed (for example with `sqlcmd`); whatever enters the conversation is sent to the service and stays in
  session transcripts; data that is read can contain malicious instructions (prompt injection).
- **Structured results:** whole columns, real types, `NULL` distinct from empty strings (console tools such as
  `sqlcmd` truncate and misrepresent data).

## Connections and credentials

- **Connection store** in `_reserved/connections.json` (ignored by git): name → server, database, login,
  profile, password. It is configuration, not a password vault: the source of truth for passwords is the
  maintainer's password manager, except for the disposable development database, whose passwords are generated
  by `db/sqlserver.ps1`.
- **The profile is declared in the store**, never in `.mcp.json`: the repository files can be edited by Claude,
  `_reserved/` cannot, so Claude cannot promote itself to the full profile.
- **The password is encrypted with DPAPI** (bound to the Windows user of that installation): useless if the
  file is copied elsewhere. Server, database and login stay in clear text, so the file is readable at a glance.
- **Write-only passwords.** Commands run by the maintainer in a terminal:

  | Command | Behaviour |
  |---|---|
  | `connections add <name>` / `edit <name>` | asks for the password interactively, hidden (`edit`: empty keeps it) |
  | `connections add <name> --from-db-setup` | the development database of the repository: takes server, database, login and password from `_reserved/sqlserver.env`, nothing to type or copy |
  | `connections list` | names, servers, databases, profiles; never the login or the password |
  | `connections test <name>` | only "ok" or "error" |
  | `connections remove <name>` | removes a connection |

  There is **no `show` command**: Claude can run terminal commands, and `show` would let it read a password.
- The repository's `.mcp.json` starts the server with **only the connection name**. The server binds to that
  connection **at startup**: no tool has a parameter to change it, so Claude cannot reach another database.
- The connection string never appears in output, error messages or the audit log.
- Connections use encryption (`Encrypt=true`); `TrustServerCertificate` is accepted **only** for `127.0.0.1` /
  `localhost`.

## Startup self-check

Before serving any request the server checks its own login and **refuses to start** if:

- the login is `sysadmin`, or can access databases other than the configured one;
- the configuration is missing or invalid.

The default profile is **read-only**; the full profile must be declared explicitly.

## Tools

Tools say **what** to do, never **where**. They are split by risk: Claude Code permissions decide which tools
Claude uses freely and which always need the maintainer's approval.

**Information and schema** (free)

| Tool | Does |
|---|---|
| `connection_info` | connection name, server, database and profile; never credentials |
| `list_tables` | tables and views, with estimated row counts |
| `describe_table` | columns, types, nullability, primary key, foreign keys, indexes |
| `find_objects` | search tables, columns, views and procedures by name |
| `get_definition` | source of a view, procedure or function |

**Reading data and performance** (free)

| Tool | Does |
|---|---|
| `query` | `SELECT` only (recognized by the parser); structured results, low default row limit (e.g. 50), long text truncated, total row count; more only on explicit request |
| `explain` | **estimated** plan, without running the query; also for data changes |
| `explain_actual` | **actual** plan: runs the query (`SELECT` only; with the full profile also data changes, under the rules of `execute`) |

Plans are returned **summarized**: main operators and costs, table and index access (scan/seek), wrong
estimates, missing index suggestions, warnings (implicit conversions, tempdb spills). Full XML only on request.

Every result states whether it is **truncated** and how many rows exist in total; plans state whether they are
**estimated** or **actual**.

**Changing data** (full profile only)

| Tool | Permission | Does |
|---|---|---|
| `execute` | free | `INSERT`, `UPDATE`/`DELETE` with `WHERE`, `CREATE` |
| `execute_destructive` | **always approval** | `DROP`, `TRUNCATE`, `UPDATE`/`DELETE` without `WHERE`, `ALTER` that drops columns; `execute` rejects these and points here |

**Test support** (full profile only)

| Tool | Permission | Does |
|---|---|---|
| `create_snapshot` | free | database snapshot before a test |
| `restore_snapshot` | **always approval** | restores the database to the snapshot |
| `run_script` | free | runs a `.sql` file from the repository's scripts folder (e.g. test data); destructive statements still need approval |

*Snapshots, not transactions:* in Playwright tests the **application** writes with its own connection; a
transaction opened by the MCP server would not undo those writes. A database snapshot restores the whole
database, whoever wrote.

**Open question (before the snapshot tools):** creating a database snapshot requires permission to create
databases at **instance** level, which a login with `db_owner` on one database does not have. Options: grant
`CREATE ANY DATABASE` to the login (it could create new databases but not access others; the startup
self-check must allow it); a **second login** used only by the snapshot tools, which already need approval;
or backup and restore instead of snapshots (slower).

## Security policy

The policy classifies every statement with the official SQL Server parser
(`Microsoft.SqlServer.TransactSql.ScriptDom`), never by searching keywords. Rejected in every profile:

- leaving the database: `USE`, three- and four-part names, linked servers;
- file and external access: `BULK INSERT`, `OPENROWSET`, `OPENDATASOURCE`, `xp_*`, `sp_OA*`,
  `sp_execute_external_script`, `CREATE ASSEMBLY`;
- system commands: `xp_cmdshell`, `SHUTDOWN`, `ALTER LOGIN` and similar;
- dynamic SQL (`EXEC('…')`, `sp_executesql`): its content cannot be checked;
- anything the parser cannot analyse (fail closed).

A batch takes the classification of its most dangerous statement.

The server's own metadata queries (e.g. `describe_table`) use parameters and `QUOTENAME`, never concatenation.
`run_script` only reads files inside the repository's scripts folder (no `..`, no absolute paths).

The real guarantee is the database login: full rights on the project database only (`db_owner`), never
`sysadmin`, no access to other databases. The server's policy is the second layer.

## Limits

Query timeout, maximum rows, maximum text length and **maximum response size**, also for `explain_actual`.
Tool descriptions contain no configuration details or secrets.

## Tests

Tests run everywhere (developer PC and Linux CI): deterministic and independent.

| Kind | Where | How |
|---|---|---|
| Pure unit tests | everywhere | no dependencies; the large majority |
| Integration | PC (Docker) and Linux CI | Testcontainers: each test starts its own SQL Server (same image as `db/docker-compose.yml`) and discards it |
| Windows-only (DPAPI) | PC only | operating-system condition; skipped in CI. Encryption sits behind an interface, so everything else is testable with a fake |

**Policy tests are table-driven:** a list of SQL statements with the expected classification. Tricky cases are
the ones that matter:

| Case | Example | Expected |
|---|---|---|
| several statements | `SELECT 1; DROP TABLE x` | destructive (the most dangerous wins) |
| `SELECT` that writes | `SELECT * INTO copy FROM t` | write |
| CTE that modifies | `WITH c AS (…) DELETE FROM c` | write |
| dynamic SQL | `EXEC('…')`, `sp_executesql` | rejected |
| leaving the database | `USE other`, `other.dbo.t`, linked server | rejected |
| file and external access | `BULK INSERT`, `OPENROWSET(BULK …)`, `OPENDATASOURCE` | rejected |
| system commands | `xp_cmdshell`, `SHUTDOWN`, `ALTER LOGIN` | rejected |
| misleading comments | `SELECT 1 /* ; DROP … */` | read |
| unparseable text | — | rejected |
| fake `WHERE` | `DELETE FROM t WHERE 1=1` | **known limit**, documented |

Other unit tests: row limit and truncation; plan summaries from sample XML files; **credentials never in output**
(force a connection error and check the message).

Integration tests: the dedicated login cannot reach other databases; the startup self-check rejects a
`sysadmin` login; snapshots; types and `NULL` in results; real plans; a few MCP protocol tests that start the
server over stdio and call tools with the official C# MCP client.

**Field test:** from a Claude Code session on a development database, a written scenario: explore the schema,
prepare data, query, read a plan, attempt a `DROP` (must ask for approval), restore the snapshot.

## Threat analysis

Based on the OWASP Top 10:2025 and the OWASP Top 10 for LLM Applications 2025. Main risks and where they are
handled:

| Risk | Handled by |
|---|---|
| Prompt injection from data (LLM01) | approval for destructive operations; no credentials; damage confined to the development database |
| Excessive agency (LLM06) | least-privilege login, fixed connection, profiles, tools split by risk, no system commands |
| Executed model output (LLM05) | Claude's SQL is untrusted input: always classified by the policy |
| Sensitive information disclosure (LLM02) | minimization, truncation, sanitized data, credentials never in output |
| Broken access control (A01) | fixed connection, rejected cross-database and file/external access, `run_script` confined |
| Misconfiguration (A02) | startup self-check, read-only default, refuse to start on bad configuration |
| Supply chain (A03) | few pinned dependencies, NuGet lock files, Dependabot with cooldown, actions pinned to SHAs |
| Injection (A05) | the server's own queries are parameterized |
| Mishandled exceptions (A10) | fail closed, sanitized errors, timeouts |
| Misinformation (LLM09) | results always state truncation, totals, estimated vs actual plans |
| Unbounded consumption (LLM10) | timeouts, row and response size limits |
