# Tasks

## 1. Domain models

- [x] 1.1 Add the audited `Goal` entity, factory, and domain errors using existing financial field limits, positive target validation, and nullable `DateOnly` target date; verify domain tests cover valid and invalid names, description boundaries, non-positive amounts, optional values, IDs, and creation auditing.
- [x] 1.2 Add the audited `GoalMovement` entity and domain error, reusing `MovementType` with nullable category; verify domain tests cover both directions, invalid enum values, references, IDs, and creation auditing.
- [x] 1.3 Add a domain test constructing a ledger outflow and goal inflow with the same transaction ID and verify both retain the reference and the transaction's shared amount.

## 2. Persistence and migration

- [x] 2.1 Expose the new entity sets and add table constants and EF configurations for field limits, `numeric(19,4)`, positive-amount check, PostgreSQL date, enum conversion, and restricted foreign keys; verify the model builds and the generated mappings match the spec.
- [x] 2.2 Generate and review an additive migration and model snapshot; verify they create both audited tables, the expected foreign keys and indexes, and the positive-amount check without modifying existing data, and that rollback drops only the new tables.
- [x] 2.3 Against an isolated PostgreSQL database when available, verify migration application and round trips for goals and goal movements including nullable fields, four-place amounts, date, all audit fields, and a shared transaction; otherwise explicitly report that PostgreSQL verification was not performed.
- [x] 2.4 Against an isolated PostgreSQL database when available, verify rejection of missing references, non-positive target amounts, and physical deletion of referenced records, and verify migration rollback; otherwise explicitly report that these database checks were not performed.

## 3. Integration verification

- [x] 3.1 Run the targeted domain tests and the backend test suite, and report failures, warnings, and any verification that could not be performed.
