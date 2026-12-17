# Design

## Context

`Transaction` owns the amount and timestamp; `LedgerMovement` references a transaction and ledger, uses the shared `MovementType` enum, and optionally references a category. Entities inherit GUID identity and explicit audit behavior from `Entity`. EF Core configurations use PostgreSQL, explicit table names, restricted foreign keys, and migrations. See the proposal and capability spec for scope and requirements.

## Goals / Non-Goals

**Goals:**

- Fit the existing domain and persistence conventions without changing existing ledger transaction behavior.
- Permit both sides of a future transfer to share a transaction without coupling their creation in this change.

**Non-Goals:**

- Implementing transfer commands, atomic multi-movement creation, balance calculations, authorization, goal CRUD APIs, or category ownership checks.
- Enforcing transfer pairing, same-ledger relationships, movement uniqueness, or transfer-specific currency rules.

## Decisions

### Separate goal and goal-movement entities

Add sealed `Goal` and `GoalMovement` entities inheriting `Entity`, using GUID v7 IDs, private setters, EF constructors, explicit creation auditing, and `Result<T>` factories with specific domain errors. Reuse the existing `MovementType` enum and its validation behavior. A separate movement table parallels `LedgerMovement` and avoids a polymorphic owner with nullable goal/ledger references and new invariants.

`Goal.LedgerId` is required. `GoalMovement` holds required `GoalId` and `TransactionId` and nullable `CategoryId`; it does not duplicate the amount or store a direct `LedgerId`. A goal uses its owning ledger's currency. There is no requirement that movements occur in pairs at this stage.

### Goal field representation

Use the existing financial name and description limits (100 and 500 characters), including the ledger's optional-description behavior. Validate a non-whitespace name and a positive target amount in the factory. Map `TargetAmount` to `numeric(19,4)` and add a positive-amount database check, matching transaction storage. Use `DateOnly?` mapped to PostgreSQL `date` for `TargetDate`; a UTC timestamp would introduce an unneeded time and timezone. No deadline-relative-to-today rule is introduced.

### Persistence and reference semantics

Add `Goals` and `GoalMovements` sets to the application context interface and concrete context, table-name constants, and separate EF configurations. Map goal-to-ledger and goal-movement-to-goal/transaction/category foreign keys with restricted physical deletion, as in existing mappings. Keep `MovementType` string conversion and domain-only enum validation consistent with ledger movements. The existing soft-delete audit marker does not imply a global query filter.

The new tables do not alter existing ledger movements, categories, or transactions. Compared with embedding goal information in a transaction, references preserve the existing one-amount model and allow independent movement categories and directions.

## Risks / Trade-offs

- [Unpaired or cross-ledger movements can be recorded] -> This is a persistence foundation, not a transfer operation; future transfer use cases must define and enforce their own atomicity, ownership, currency, and pairing rules.
- [PostgreSQL-specific constraints and migration behavior cannot be proven by domain tests or an in-memory provider] -> Verify migration, foreign keys, amount checks, round trips, and rollback against PostgreSQL when available, and report any unavailable verification.
- [Numeric storage rounds to four fractional places] -> Match existing transaction precision and check positivity at the database as well as in the domain.

## Migration Plan

Generate and review a migration and model snapshot that add the two tables, foreign keys, indexes, and target-amount check without modifying existing data or shared migration history. Apply it normally after deployment. Rolling the migration back drops both new tables and permanently deletes their goal and movement data; preserve that data before rollback if needed.
