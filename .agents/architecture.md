# Backend architecture

## Responsibilities

| Area | Responsibility |
| --- | --- |
| `SharedKernel` | Shared primitives such as audit/identity bases, `Error`, and `Result`. |
| `Core/Domain` | Business entities, behavior, enums, and domain errors. Depends on SharedKernel. |
| `Core/Application` | Feature-organized use cases, commands and queries, validation, DTOs, and interfaces for required services. Depends on Domain and SharedKernel. |
| `External/Persistence` | EF Core/PostgreSQL context, configurations, migrations, repositories, read views, and unit of work. Implements application abstractions. |
| `External/Infrastructure` | Technical service implementations, including password hashing, token providers, and authentication/authorization configuration. Implements application abstractions. |
| `External/Presentation` | HTTP endpoints, request binding, response mapping, endpoint registration, and HTTP middleware. |
| `WebApi` | Composition root: configuration, service registration, HTTP pipeline, and endpoint mapping. |
| `Tests` | Separate projects for domain and application unit tests. |

Dependencies should point toward the core: use cases depend on application abstractions rather than concrete persistence or infrastructure implementations. Follow the actual project references when changing dependencies; do not assume strict isolation where the existing code has framework dependencies.

## Request flow

An endpoint binds a request and sends a command or query through `ISender`. Its validation decorator runs a registered validator before dispatching to the handler. Handlers orchestrate domain behavior through application abstractions; write use cases can persist changes through a repository and unit of work, while read use cases can use a view that projects to a DTO. WebApi wires the layers together.

The legacy `Backend/README.md` contains template-era details that may not describe the current implementation; verify against the code and project files.
