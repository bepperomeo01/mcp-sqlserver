# Changelog

One entry per pull request, newest first: what changed and why.

## 2026-11-29 — Initial commit: project skeleton and repository configuration

- Solution with the four projects of the architecture (`Host`, `Core`, `Infrastructure`, `Tests`) and a first
  unit test; repository configuration (CI, security scan, ruleset, labels, Dependabot) and the development
  database in a container (`db/`).
- Why: the CI must run green once before it becomes a required check of the `main` ruleset; from here on
  every change goes through a pull request.
