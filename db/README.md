# Development database

SQL Server 2022 (Developer edition) in a container, dedicated to this project and isolated from any other.
Reachable only from this machine (`127.0.0.1`).

## Setup (once)

1. Copy `db/sqlserver.env.example` to `_reserved/sqlserver.env` and fill it in: a strong `sa` password and a
   `PROJECT_NAME` unique to this project.
2. Start: `docker compose -f db/docker-compose.yml --env-file _reserved/sqlserver.env up -d`
3. Create the database and the dedicated login, as `sa` (see the header of `db/init/01-create-app-login.sql`).
   Tools and Claude connect **only** with this login, never as `sa`.

## Daily use

| Goal | Command (from the repository root, with `-f db/docker-compose.yml --env-file _reserved/sqlserver.env`) |
|---|---|
| Stop at the end of the day (data kept) | `docker compose ... stop` |
| Start again | `docker compose ... up -d` |
| Remove container and network (data kept in the volume) | `docker compose ... down` |
| **Delete everything, data included** | `docker compose ... down -v` |

Connection: server `127.0.0.1,<MSSQL_HOST_PORT>`, trust the server certificate (self-signed, local only).

## Backup and restore

Paths are **inside the container** (Linux): `/var/opt/mssql/backup/<Db>.bak` is `db/backup/<Db>.bak` on the
host. Backup files are never committed.
