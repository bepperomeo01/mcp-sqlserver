# Changelog

One entry per pull request, newest first: what changed and why.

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
