# Project guidance

## Project overview

wall-et is the backend for a personal and shared finance app. Users own or belong to ledgers (Owner or Member role) that hold transactions, categories, and savings goals. Authentication uses JWT access tokens with rotating refresh tokens.

- Stack: .NET 11 (`net11.0`; `Backend/global.json` selects the Microsoft.Testing.Platform runner), ASP.NET Core minimal APIs, EF Core with Npgsql on PostgreSQL 18, FluentValidation, Serilog, and xUnit v3 with NSubstitute on Microsoft.Testing.Platform. Package versions live in `Backend/Directory.Packages.props`.
- Requests go through the project's own `ISender`, not MediatR. Expected failures return `Result`/`Error` instead of throwing exceptions.
- `Backend/README.md` covers setup, configuration, running the API, the route overview, and the Docker image.

## Repository layout

| Path | Contents |
| --- | --- |
| `Backend/SharedKernel` | Shared primitives (`Entity`, `AuditableEntity`, `Error`, `Result`) and general-purpose `Extensions`. |
| `Backend/Core/Domain` | Entities, domain behavior, domain services, and domain errors. |
| `Backend/Core/Application` | Use cases (commands/queries), validators, DTOs, and abstractions. |
| `Backend/External/Persistence` | EF Core context, configurations, migrations, repositories, views, and unit of work. |
| `Backend/External/Infrastructure` | Authentication, token providers, hashing, and other technical services. |
| `Backend/External/Presentation` | Minimal API endpoints and HTTP concerns. |
| `Backend/WebApi` | Composition root and configuration. |
| `Backend/Tests` | `Domain.UnitTests` and `Application.UnitTests`. |
| `Backend/docker` | Local PostgreSQL `docker-compose.yml` and `.env.example`. |
| `openspec/` | Specifications (`specs/`) and change proposals (`changes/`). See [Spec-driven workflow](#spec-driven-workflow-openspec). |
| `.agents/` | Detailed architecture and per-layer conventions. |
| `.github/workflows/dotnet.yml` | CI: restore, build, and test `Backend/wall-et.sln`. |

## Common commands

Run from `Backend/` unless noted. See `Backend/README.md` for configuration and first-time setup.

- Build: `dotnet build wall-et.sln`
- Unit tests: `dotnet test wall-et.sln`
- Local database (from `Backend/docker`, after creating `.env` from `.env.example`): `docker compose up -d`
- New migration: `dotnet ef migrations add <Name> --project External/Persistence --startup-project WebApi`
- Run the API: `dotnet run --project WebApi`

## Spec-driven workflow (OpenSpec)

The project uses [OpenSpec](https://github.com/Fission-AI/OpenSpec) (`schema: spec-driven`, see `openspec/config.yaml`) to agree on behavior before implementing it.

- `openspec/specs/<capability>/spec.md` is the current agreed behavior and the source of truth for requirements.
- `openspec/changes/<change>/` is an in-progress change: `proposal.md` (why and what), `design.md` (decisions, including concurrency and retry behavior), `tasks.md` (implementation checklist), and delta `specs/`.
- `openspec/changes/archive/` holds completed changes. Read them for background; do not edit them.

When to use it:

- Before any task, run `openspec list` and `openspec list --specs`, then read the specs and active changes for the affected area. If the task belongs to an active change, work from that change's artifacts.
- Create a change for non-trivial work: new behavior or capabilities, new or changed endpoints and contracts, breaking changes, and schema or invariant changes.
- Skip it for bug fixes that restore specified behavior, refactors without behavior changes, test-only changes, and documentation.
- If unsure, ask whether the work should go through OpenSpec.

How to use it:

1. Propose: create the change and its artifacts. Explore first when requirements are unclear.
2. Apply: implement the tasks in `tasks.md` in order and check each one off as it is completed. If the implementation must diverge from the plan, update the change's artifacts first so they stay consistent.
3. Archive: after implementation and verification, archive the change so its delta specs merge into `openspec/specs`.

The OpenSpec skills or commands (propose, explore, apply, update, sync, archive) run these steps when available. Otherwise use the `openspec` CLI (`openspec --help`).

- If the code and the specs disagree, stop and report the conflict instead of silently choosing one.
- Record concurrency, idempotency, and retry decisions in the change's `design.md`.

## Where to look

Read the relevant guides before changing code, not after:

| Task | Read |
| --- | --- |
| Any change | `.agents/architecture.md`: layers, request flow, and the concurrency and retry checklist |
| Any C# change | `.agents/code-style.md`: line breaks, naming, member order, responsibilities, and code quality |
| Entities, invariants, domain errors | `.agents/domain.md` |
| Commands, queries, validators, DTOs | `.agents/application.md` |
| EF configurations, migrations, repositories, views, transactions, locking | `.agents/persistence.md` |
| Authentication, hashing, tokens, external services | `.agents/infrastructure.md` |
| Endpoints and HTTP contracts | `.agents/presentation.md` |
| Writing or changing tests | `.agents/testing.md` |
| Required behavior | `openspec/specs` and active `openspec/changes` |
| Reusable helpers | `Backend/SharedKernel/Extensions` |

- Before writing a new feature, find a similar existing feature (for example `Ledgers` or `Users`) across all layers and mirror its structure.
- When sources disagree, follow this order: the user's instructions, the active OpenSpec change, `openspec/specs`, `.agents` guides, existing code patterns.
- Check official documentation instead of relying on memory for version-specific behavior or APIs, especially .NET 11 and C#, ASP.NET Core, EF Core and Npgsql, PostgreSQL semantics (constraints, isolation levels, locks), FluentValidation, and xUnit v3 / Microsoft.Testing.Platform. Match the versions in `Backend/Directory.Packages.props`. In the final summary, say which behavior came from documentation rather than from tests.

## Coding rules

- Follow the existing architecture and conventions in the area being changed.
- Across all layers, match the established formatting and naming patterns in surrounding code, including spacing, line breaks, and fluent chains. Follow the applicable `.editorconfig` rules, including `Backend/.editorconfig` for backend code.
- Do not use magic strings. Give meaningful string values named constants in an appropriate location and reuse them where applicable.
- Use appropriate built-in string methods for null, empty, and whitespace validation, preserving the intended distinction between them.
- Check `Backend/SharedKernel/Extensions` for reusable helpers before adding new ones. Extract frequently repeated, general-purpose code into extensions when useful; keep domain logic out of SharedKernel.
- Preserve unrelated user changes. Keep changes focused and verify them with relevant tests.
- For every change, assess multi-instance concurrency and retry/idempotency risks, including shared state and external effects. Follow the checklist in `.agents/architecture.md`; explain the protections and verification in the final summary, or say why the assessment is not applicable.

## Definition of done

- The solution builds, and targeted plus relevant Domain/Application unit tests pass.
- If an OpenSpec change applies, its `tasks.md` reflects the work, and its artifacts match the implementation.
- The final summary states what was verified, what was not, any failures or warnings, and the concurrency and retry assessment.
