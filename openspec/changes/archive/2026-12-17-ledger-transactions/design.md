# Design

## Context

See the proposal for motivation and the capability specs for the persistence contract. The backend uses EF Core with PostgreSQL; its `ApplicationDbContext` discovers entity configurations from the persistence assembly, and migrations are checked in. `SharedKernel.Entity` provides a GUID ID and created/updated/deleted timestamps and nullable actor IDs. Auditing is set explicitly by entity methods, not automatically by the context. The existing test project is focused on application unit tests and does not provide PostgreSQL persistence coverage.

## Goals / Non-Goals

**Goals:**
- Fit the existing domain, audit, EF Core, and migration conventions without changing existing user or authentication behavior.
- Preserve references and monetary values in the database, and exercise the real PostgreSQL schema in tests.
- Make the data model usable by later income and same-currency transfer workflows without implementing those workflows now.

**Non-Goals:**
- Financial APIs, balance calculations, category seeding, permission evaluation, invitations, or membership administration.
- Cross-table category-scope or same-currency enforcement in this phase; no financial write workflow is exposed here.
- Currency conversion, different per-movement amounts, or changes to the existing global soft-delete behavior.

## Decisions

### Five audited entities and explicit relationships

Use the existing `Entity` base for `Ledger`, `LedgerMember`, `Category`, `Transaction`, and `LedgerMovement`, including GUID IDs and all six audit fields. Follow the existing entity convention of UTC timestamps and explicit audit calls. Each member references one ledger and user; each optional category ledger reference identifies the category as system-wide when null; each movement references one ledger, one transaction, and optionally one category. The category belongs on the movement, not the transaction, so each ledger can classify its own side independently. An audited surrogate ID for each link is chosen over a composite primary key to match `Entity` and retain audit history.

Use required foreign keys and indexes for relationships, with optional category and category-ledger foreign keys. Configure restrictive/no-action physical deletes for the new financial relationships to avoid cascading loss of financial records; soft deletion remains an audit marker, and this phase introduces no implicit query filters or cascade behavior. A partial unique index on active `(LedgerId, UserId)` memberships prevents duplicate active memberships while permitting historical soft-deleted rows. Restoring a membership that conflicts with an active one must fail. No unique `(TransactionId, LedgerId)` constraint or mandatory movement count is imposed; transfer composition remains future workflow logic.

### Store limited values explicitly

Store membership roles and movement types as stable strings (`Owner`/`Member` and `Inflow`/`Outflow`) with domain-level validation, without database check constraints; direct database writes can insert unsupported values. The role and movement type columns use unbounded text. A ledger stores an uppercase three-letter ISO 4217 currency code in a fixed-size field, with format validation in the domain but no database format check. A maintained registry of currently assigned ISO codes is not introduced in this phase; callers are responsible for selecting an ISO code. Name fields are required and bounded to 100 characters; descriptions are bounded to 500 characters, with ledger description optional and transaction description required. These length and nullability choices are initial schema defaults, not user-facing API validation rules.

### Amount and time representation

Store the transaction's positive amount using PostgreSQL `numeric(19,4)` mapped to `decimal`, with a database check for values greater than zero. A single shared amount plus directional movement types avoids signed-amount ambiguity. The four-place storage scale is not a guarantee of currency-specific minor-unit validation: PostgreSQL can round inputs with excess fractional digits. Future write workflows must explicitly validate accepted precision rather than rely on the database to reject excess digits. Store the transaction date and time as a UTC `timestamp with time zone`, following the existing UTC audit timestamp convention. The record represents an instant, not a local date plus time-zone identifier.

### Deferred cross-row and access rules

The initial foreign keys verify existence only. They do **not** prevent a movement from referencing another ledger's category or a transaction from linking ledgers with different currencies. Before any financial write workflow is exposed, it must ensure a selected category is system-wide or belongs to the movement's ledger, and must reject transactions spanning currencies; validation must remain correct under concurrent writes and changes to related records. Until then, direct database writes can create data that violates those future rules. A single amount cannot represent a converted transfer; supporting that later requires a revised model.

`LedgerMember` stores roles but does not itself enforce authorization, require an owner, or define permission differences. Future endpoints must implement membership and permission checks before exposing ledger data. The creator audit field is not an ownership or authorization substitute.

### Persistence verification

Add the sets to `IApplicationDbContext` and `ApplicationDbContext`, configurations and table-name constants under the existing persistence project, and a checked-in EF migration and snapshot. Use domain unit tests for audit and value behavior plus PostgreSQL-backed persistence tests for migration application, round trips, foreign keys, checks, the active-member index, and migration rollback. Do not rely on EF's in-memory provider to validate PostgreSQL constraints.

## Risks / Trade-offs

- [Cross-table rules are not enforced yet] -> Keep financial write endpoints out of this change; make the safeguards explicit prerequisites for subsequent workflows and test them there.
- [Four-place storage can round higher-precision input] -> Validate input precision in future write workflows and test exact four-place round trips now.
- [Three-letter format alone does not establish a currently assigned ISO code] -> Require callers to provide ISO 4217 codes; add registry validation separately if needed.
- [Soft-deleted rows still exist and are visible without explicit filtering] -> Preserve current conventions; define access and filtering with future workflows, including how restored memberships handle unique-index conflicts.
- [UTC timestamps lose the original local timezone] -> Preserve the instant; introduce a separate timezone field later only if required.

## Migration Plan

Generate a migration after the existing migrations, creating the five new tables, foreign keys, checks, and indexes without modifying existing user or refresh-token rows. Apply it against a representative PostgreSQL database and test inserts and reads. Rollback drops the new tables in dependency order; this is destructive to any financial records added after deployment, so back up or export such data before rolling back. There is no existing financial data to backfill.
