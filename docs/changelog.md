# Changelog

One entry per pull request, newest first: what changed and why.

## 2026-11-30 — feat(connections): connection store with DPAPI and maintainer commands (#4)

- `connections add/edit/list/test/remove`: the connection store in `_reserved/connections.json`, with the
  password protected by DPAPI (current Windows user) and never shown; `test` answers only `ok` or `error`.
- `add --from-db-setup` takes the development database's connection from `_reserved/sqlserver.env`, written by
  `db/sqlserver.ps1 setup`, so nothing is typed or copied.
- The profile (read-only by default, or full) is stored with the connection, not in `.mcp.json`.
- Connection strings are built in one place: always encrypted, the server certificate trusted only on
  `127.0.0.1` / `localhost`.
- Why: the MCP server needs a fixed connection whose credentials Claude never sees; the first run of the setup
  showed that copying passwords by hand is error-prone.

## 2026-11-30 — chore: align with workbench templates (coding rules v2) (#3)

- Coding rules version 2: rule 29, Conventional Commits for commit messages and pull request titles. The
  `pr-title` workflow checks the title (it becomes the commit on `main` with squash and merge) and joins the
  required checks of the `main` ruleset; the `.githooks/commit-msg` hook checks local commits
  (`git config core.hooksPath .githooks`, once per clone).
- Dependabot: `chore(deps)`/`chore(ci)` prefixes, `dependencies`/`nuget`/`github_actions` labels, minor and
  patch updates grouped into one pull request per ecosystem.
- Why: a readable history on `main` with a consistent format, checked automatically; less Dependabot noise.

## 2026-11-29 — Align the repository with the corrected templates (#2)

- Development database managed by `db/sqlserver.ps1` (setup, start, stop, status, remove): it generates the
  passwords, picks a free port, creates the database and the dedicated login and checks its rights. The
  Compose project now has its own name (`name:` in `db/docker-compose.yml`).
- Claude Code may not run shell commands that mention `_reserved/`; Claude review skips Dependabot pull
  requests; CA1707 (underscores in names) is off in `tests/`; `db/backup/.gitkeep` is no longer ignored.
- Why: fixes found in the first run of the repository creation procedure. Without its own project name,
  Compose used the folder name (`db`, the same in every repository), so another project replaced this
  container; typing passwords by hand put them in the shell history; Dependabot workflows get no secrets.

## 2026-11-29 — Initial commit: project skeleton and repository configuration

- Solution with the four projects of the architecture (`Host`, `Core`, `Infrastructure`, `Tests`) and a first
  unit test; repository configuration (CI, security scan, ruleset, labels, Dependabot) and the development
  database in a container (`db/`).
- Why: the CI must run green once before it becomes a required check of the `main` ruleset; from here on
  every change goes through a pull request.
