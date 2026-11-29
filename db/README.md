# Development database

SQL Server 2022 (Developer edition) in a container, dedicated to this project and isolated from any other.
Reachable only from this machine (`127.0.0.1`). Disposable: it can be removed and recreated at any time.

Requires Docker Desktop running and PowerShell 7.

## Commands

| Goal | Command |
|---|---|
| First setup (or recreate after `remove`) | `.\db\sqlserver.ps1 setup` |
| Start / stop (data kept) | `.\db\sqlserver.ps1 start` / `stop` |
| State and connection data | `.\db\sqlserver.ps1 status` |
| **Delete container and data** | `.\db\sqlserver.ps1 remove -Force` |

`setup` generates the `sa` and application passwords, picks the first free port from 1434, writes
`_reserved/sqlserver.env`, starts the container, creates the database and the **dedicated login**
(`db_owner` on this database only, never `sysadmin`) and checks its rights. Passwords are never printed.
Tools and Claude connect only with the dedicated login, never as `sa`, and never read `_reserved/`.

Connection: server `127.0.0.1,<port>` (`localhost` may resolve to IPv6 on Windows), trust the server
certificate (self-signed, local only).

## Backup and restore

Paths are **inside the container** (Linux): `/var/opt/mssql/backup/<Db>.bak` is `db/backup/<Db>.bak` on the
host. Backup files are never committed.
