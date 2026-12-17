# Proposal

## Why

The financial model can record ledger movements but cannot represent savings goals or movements into and out of them. Goal records and transaction-linked goal movements provide the foundation for future transfers without duplicating transaction amounts.

## What Changes

- Add audited goals belonging to a ledger, with a name, optional description, positive target amount, and optional calendar target date.
- Add audited goal movements referencing a goal, an existing transaction, a movement type, and an optional category, following ledger movement conventions.
- Allow a ledger movement and a goal movement to reference the same transaction so a future ledger-to-goal transfer can represent an outflow and an inflow with one shared amount.
- Add persistence mappings, schema migration, and tests for the new records and their constraints.
- Leave transfer operations, balances, goal management APIs, and transfer-specific business rules out of scope.

## Capabilities

### New Capabilities

- `goal-transactions`: Persistent ledger-owned goals and transaction-linked goal movements.

### Modified Capabilities

None.

## Impact

- Backend domain entities, validation errors, application database abstraction, EF Core context and configurations, migrations, and domain tests.
- PostgreSQL gains `Goals` and `GoalMovements` tables; existing transaction and ledger movement data and behavior remain unchanged.
- No new endpoints, transaction workflows, or dependencies are planned.
