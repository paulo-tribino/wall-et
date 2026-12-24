# Backend architecture

## Responsibilities

| Area | Responsibility |
| --- | --- |
| `SharedKernel` | Shared primitives such as audit/identity bases, `Error`, and `Result`. |
| `Core/Domain` | Business entities, behavior, domain services, enums, and domain errors. Depends on SharedKernel. |
| `Core/Application` | Feature-organized use cases, commands and queries, validation, DTOs, and interfaces for required services. Depends on Domain and SharedKernel. |
| `External/Persistence` | EF Core/PostgreSQL context, configurations, migrations, repositories, read views, and unit of work. Implements application abstractions. |
| `External/Infrastructure` | Technical service implementations, including password hashing, token providers, and authentication/authorization configuration. Implements application abstractions. |
| `External/Presentation` | HTTP endpoints, request binding, response mapping, endpoint registration, and HTTP middleware. |
| `WebApi` | Composition root: configuration, service registration, HTTP pipeline, and endpoint mapping. |
| `Tests` | Separate projects for domain and application unit tests; use persistence and presentation integration test projects when present. |

Dependencies should point toward the core: use cases depend on application abstractions rather than concrete persistence or infrastructure implementations. Follow the actual project references when changing dependencies; do not assume strict isolation where the existing code has framework dependencies.

## Request flow

An endpoint binds a request and sends a command or query through `ISender`. Its validation decorator runs a registered validator before dispatching to the handler. Handlers orchestrate domain behavior through application abstractions; write use cases can persist changes through a repository and unit of work, while read use cases can use a view that projects to a DTO. WebApi wires the layers together.

## Concurrency and retry review

For every change, assess whether the following apply; do not assume a single request or application instance:

1. Identify shared state, business invariants, competing reads and writes, and all paths that can change the same state. Consider stale reads, lost updates, duplicate creation, deletion races, and authorization changes during an operation.
2. Choose protections that work across instances, such as database constraints, atomic conditional writes, optimistic concurrency, or transactions and appropriately scoped locks. An in-process lock, cache, or check-then-write sequence alone is not sufficient. Ensure every competing path participates in any locking protocol.
3. Define behavior for duplicate requests, concurrent execution, retries, timeouts, cancellation, and an unknown commit outcome. Prefer idempotent effects where appropriate; explicitly define safe conflict or rejection behavior where replay must not succeed, such as security-sensitive token rotation.
4. Account for side effects outside the database and process failure between steps. A database transaction alone cannot make an external call atomic; use an appropriate durable delivery or deduplication strategy when needed, or report the limitation.
5. Add relevant tests for the invariant, conflicts, and repeat execution. Use real PostgreSQL and independent contexts or connections when database concurrency or constraints are part of the guarantee; report verification that could not be performed.

Apply the more specific layer and testing guidance as appropriate. Record relevant decisions in the change's design or implementation notes, and summarize the protections and verification, or why they do not apply.

The legacy `Backend/README.md` contains template-era details that may not describe the current implementation; verify against the code and project files.
