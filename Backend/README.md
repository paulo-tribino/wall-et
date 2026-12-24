# wall-et backend

wall-et is a personal and shared finance API. Users own or belong to ledgers, as an Owner or a Member, and ledgers hold transactions, categories, and savings goals. Authentication uses short-lived JWT access tokens with rotating refresh tokens.

## Tech stack

- .NET 11 and ASP.NET Core minimal APIs
- EF Core with Npgsql on PostgreSQL 18
- FluentValidation for request validation
- Serilog for structured logging
- OpenAPI with a Scalar API reference
- xUnit v3 and NSubstitute on Microsoft.Testing.Platform

Package versions are managed centrally in `Directory.Packages.props`.

## Architecture

| Project | Responsibility | References |
| --- | --- | --- |
| `SharedKernel` | Shared primitives: `Entity`, `AuditableEntity`, `Error`, `Result`, and general-purpose extensions. | None |
| `Core/Domain` | Entities, domain behavior, domain services, and domain errors. | SharedKernel |
| `Core/Application` | Use cases (commands and queries), validators, DTOs, and abstractions for repositories, views, and services. | Domain |
| `External/Persistence` | EF Core context, configurations, migrations, repositories, views, and unit of work. | Application |
| `External/Infrastructure` | Authentication, JWT and refresh-token providers, and password hashing. | Application |
| `External/Presentation` | Minimal API endpoints, middleware, and HTTP concerns. | Infrastructure |
| `WebApi` | Composition root: configuration, service registration, and the HTTP pipeline. | Persistence, Presentation |
| `Tests` | `Domain.UnitTests` and `Application.UnitTests`. | |

An endpoint binds the request and sends a command or query through the project's `ISender`, without MediatR. A validation decorator runs the registered validator, then the handler orchestrates domain behavior. Commands save through repositories and `IUnitOfWork`, and queries project to DTOs through views. Expected failures are returned as `Result`/`Error` values instead of exceptions.

See [`../.agents/architecture.md`](../.agents/architecture.md) for more detail.

## Getting started

Run commands from this `Backend/` folder unless noted.

### Prerequisites

- .NET 11 SDK
- Docker, for the local PostgreSQL database
- The EF Core CLI: `dotnet tool install --global dotnet-ef`

### 1. Start PostgreSQL

```bash
cd docker
cp .env.example .env   # then set POSTGRES_DB, POSTGRES_USER, and POSTGRES_PASSWORD
docker compose up -d
```

### 2. Configure the API

The API reads these settings:

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | Npgsql connection string, for example `Host=localhost;Port=5432;Database=<db>;Username=<user>;Password=<password>` |
| `JwtConfigurations:Issuer` / `Audience` | JWT issuer and audience |
| `JwtConfigurations:SecretKey` | JWT signing key |
| `JwtConfigurations:AccessTokenExpiresInMinutes` | Access token lifetime (default `5`) |
| `JwtConfigurations:RefreshTokenExpiresInDays` | Refresh token lifetime (default `30`) |

Keep secrets out of source control. For local development, use user secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection-string>" --project WebApi
dotnet user-secrets set "JwtConfigurations:SecretKey" "<secret-key>" --project WebApi
```

In other environments, use environment variables such as `ConnectionStrings__DefaultConnection` and `JwtConfigurations__SecretKey`.

### 3. Apply migrations

In the `Development` environment, the API applies pending migrations at startup. Startup fails if the model has changes that no migration covers.

In other environments, migrations are not applied at startup. Apply them as a separate step:

```bash
dotnet ef database update --project External/Persistence --startup-project WebApi
```

### 4. Run the API

```bash
dotnet run --project WebApi
```

The API listens on `http://localhost:5129` (and on `https://localhost:7072` with the `https` launch profile). In Development, the API reference is at `/scalar/v1` and the OpenAPI document at `/openapi/v1.json`.

## API overview

The Scalar reference is the authoritative description of requests and responses. Routes by area:

| Area | Method and route | Auth |
| --- | --- | --- |
| Health | `GET /health` | Anonymous |
| Authentication | `POST /api/auth/login` | Anonymous |
| | `POST /api/auth/refresh` | Anonymous (refresh token in body) |
| | `POST /api/auth/logout` | Anonymous (refresh token in body) |
| Users | `POST /api/users` | Anonymous |
| | `GET /api/users`, `GET /api/users/{id}` | Authenticated (active user) |
| | `PUT /api/users/me/profile`, `PUT /api/users/me/password` | Authenticated (own account only) |
| | `DELETE /api/users/me` | Authenticated (own account only) |
| Ledgers | `GET /api/ledgers`, `POST /api/ledgers` | Authenticated |
| | `GET`, `PUT`, `DELETE /api/ledgers/{ledgerId}` | Authenticated |
| | `GET /api/ledgers/{ledgerId}/members` | Authenticated |
| | `DELETE /api/ledgers/{ledgerId}/members/{memberId}` | Authenticated |
| | `PUT /api/ledgers/{ledgerId}/members/{memberId}/role` | Authenticated |
| Ledger transactions | `GET`, `POST /api/ledgers/{ledgerId}/transactions` | Authenticated |
| | `GET`, `PUT`, `DELETE /api/ledgers/{ledgerId}/transactions/{transactionId}` | Authenticated |

Ledger routes are scoped to the caller's active memberships. Only Owners can change a ledger or its members. Any member can read and record its transactions.

`GET /api/users`, `GET /api/ledgers`, and `GET /api/ledgers/{ledgerId}/members` return cursor pages with `items`, `pageSize`, `hasNextPage`, and `nextCursor`. Results are ordered by ID ascending. Optional query parameters:

- `pageSize`: defaults to 20; accepts 1 through 100.
- `cursor`: the previous response's `nextCursor`. Omit it for the first page; `nextCursor` is null on the last page.

An invalid `pageSize` or `cursor` returns `400 Bad Request`.

### Ledger transactions

`POST` and `PUT` take the same body:

```json
{
  "description": "Groceries",
  "amount": 12.5,
  "occurredAt": "2026-01-31T18:30:00Z",
  "type": 1,
  "categoryId": null
}
```

- `type` is a number: `0` Inflow, `1` Outflow.
- `occurredAt` must be UTC, with the `Z` suffix, after `0001-01-01` and before `9999-12-31`.
- `amount` must be positive and is never rounded: at most 15 integer digits and four decimal places.
- `categoryId` is optional and must be a system category or one of this ledger. `PUT` also accepts the current category if it has since been deleted.

`POST` returns `201 Created` with the transaction ID. It has no idempotency key, so retrying after a lost response can record a duplicate. `PUT` and `DELETE` return `204 No Content`.

`GET /api/ledgers/{ledgerId}/transactions` pages like the lists above, but orders by `occurredAt`, newest first, then by ID descending. Its `cursor` must be a transaction of that ledger. If that transaction's date changes between requests, the next page can skip or repeat items.

Owners can change or delete any transaction in the ledger; Members only those they recorded in it. A transaction can be shared with other ledgers and goals:

- Changes to `description`, `amount`, and `occurredAt` apply everywhere it is used.
- Changing `type` flips the type of all its other movements.
- The category belongs to this ledger only, and `PUT` without `categoryId` clears it.
- `DELETE` removes the transaction everywhere. Repeating it returns `404`.
- Deleting, or changing anything but the category, requires the same rights in every affected ledger that is not deleted.

| Status | Cause |
| --- | --- |
| `400` | Invalid field, category, `pageSize`, or `cursor` |
| `401` | Missing or invalid token, or deleted user |
| `403` | No right to change the transaction, in this or another affected ledger |
| `404` | Unknown or deleted ledger or transaction, or the caller is not a member |

## Database and migrations

```bash
# Add a migration after changing the model
dotnet ef migrations add <Name> --project External/Persistence --startup-project WebApi

# Apply migrations
dotnet ef database update --project External/Persistence --startup-project WebApi

# Remove the last migration if it has not been applied anywhere
dotnet ef migrations remove --project External/Persistence --startup-project WebApi
```

Review generated migrations and the model snapshot before committing. See [`../.agents/persistence.md`](../.agents/persistence.md) for the migration policy.

## Testing

```bash
dotnet test wall-et.sln
```

This runs the Domain and Application unit tests. CI ([`../.github/workflows/dotnet.yml`](../.github/workflows/dotnet.yml)) restores, builds, and tests the solution on pushes and pull requests to `main`.

## Docker image

Build from this `Backend/` folder:

```bash
docker build -f WebApi/Dockerfile -t wall-et-api .
```

Run it with configuration supplied through environment variables:

```bash
docker run --rm -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="<connection-string>" \
  -e JwtConfigurations__Issuer="<issuer>" \
  -e JwtConfigurations__Audience="<audience>" \
  -e JwtConfigurations__SecretKey="<secret-key>" \
  wall-et-api
```

The container listens on port `8080`. The Scalar reference is only available when `ASPNETCORE_ENVIRONMENT=Development`.

## Contributing

- [`../AGENTS.md`](../AGENTS.md): project guidance for contributors and coding agents.
- [`../.agents/`](../.agents/): architecture and per-layer conventions.
- [`../openspec/`](../openspec/): specifications and change proposals. Non-trivial changes go through the OpenSpec workflow described in `AGENTS.md`.
- `.editorconfig`: formatting and style rules.
