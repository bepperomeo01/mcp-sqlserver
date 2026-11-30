# Coding rules

**Version 2 — 2026-11-30**

General rules shared by all repositories. This file is **identical in every repository** and is never edited
here: the original lives in the maintainer's workbench, and updates arrive through a pull request.
Project-specific rules (architecture, where things go) are in this repository's `CLAUDE.md`.

## Language and style

1. **English** for everything in the repository: code, comments, `CLAUDE.md`, `docs/`, commit messages,
   pull request descriptions, review comments.
2. Style is defined by `.editorconfig` and checked in CI with `dotnet format`: no style discussions in reviews.
3. Comments explain **why**, not what: the code already says what.

## Structure

4. Small classes and methods, each with a single responsibility.
5. No dead or commented-out code: history is in git.

## Reuse and consistency

6. **Reuse before creating.** Before implementing something, check whether the problem is already solved in
   the repository. If it is, use that solution or extend it; never add a second solution to the same problem.
7. **Consistent user interfaces.** Every page type follows its **model page**, defined in the initial design,
   with shared components. The same thing is always done the same way: an application that does the same
   thing in different ways looks like a patchwork to its users.

## Performance and data access

8. **No database calls inside loops.** More generally, move out of loops anything that can be done once.
9. **Async all the way:** never block on async code with `.Result` or `.Wait()`.
10. Always pass the `CancellationToken` down the chain of async calls.
11. Keep transactions short: no external calls and no waiting inside a transaction.

## Errors and logging

12. Never swallow an exception with an empty `catch`: handle it or let it propagate.
13. Structured logging: parameters separate from the message template.
14. **Never log sensitive data:** passwords, tokens, connection strings, personal data.

## Security

15. No secrets in code or in versioned configuration files: they go in `_reserved/` (ignored by git) or in
    GitHub secrets.
16. Parameterized queries whenever code builds SQL: never concatenate strings.
17. Validate input at the boundary of the application (APIs, MCP tools, forms); trust data inside.
18. Least privilege for every component.

## Build

19. Nullable reference types enabled; warnings treated as errors.
20. Dependency injection for services.

## Dates, cultures and numbers

21. Store and process dates in **UTC**; convert to local time only for display. Use `TimeProvider` so time
    can be controlled in tests.
22. Machine-readable formats use `CultureInfo.InvariantCulture`.

## Tests

23. Every bug fix comes with a test that reproduces the bug.
24. Tests are designed **from the start to run anywhere** (developer PC and Linux CI): deterministic,
    independent of each other, no dependency on current time, execution order, network or external state.
    Integration tests bring their own dependencies (e.g. a database in a container with Testcontainers).
    Pragmatic exception: tests that can only run on Windows are marked with the operating-system condition and
    run on the developer PC; in CI they are reported as skipped, not failed.
25. Test framework: **xUnit**.

## Dependencies

26. Few dependencies, pinned versions, updates through Dependabot.

## Pull requests and documentation

27. One pull request, one topic: no unrelated changes.
28. `docs/` and the changelog are updated **in the same pull request** as the code they describe.
29. **Conventional Commits** for commit messages and pull request titles:
    `<type>[(scope)][!]: <description>`, with type `feat`, `fix`, `docs`, `chore`, `refactor`, `test`, `style`,
    `ci`, `perf`, `build` or `revert`. With squash and merge the pull request title becomes the commit on `main`,
    so CI checks the title (workflow `pr-title`); the `commit-msg` hook checks local commits.
