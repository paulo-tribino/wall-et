# Proposal

## Why

The application has users but no financial data model for recording income or organizing it by ledger and category. A persistent foundation is needed before income and, later, transfers can be implemented.

## What Changes

- Introduce audited ledger, ledger-member, category, transaction, and ledger-movement entities and their PostgreSQL tables.
- Store ledger currency as an ISO 4217 code and membership roles as Owner or Member.
- Allow global system categories and ledger-specific categories; associate an optional category with each movement rather than with the transaction.
- Represent a transaction with one positive, four-decimal amount and a date and time; associate inflow or outflow movements with it.
- Prepare for future transfers through multiple movements, with same-currency transfers and category scope as rules for future write workflows.
- Add EF Core mappings, a migration, and tests for the model and persistence.

## Capabilities

### New Capabilities

- `ledger-membership`: Persistent ledgers, currencies, and ledger membership roles.
- `transaction-categories`: System and ledger-specific categories and their association with movements.
- `ledger-transactions`: Persistent transactions and inflow/outflow movements linking them to ledgers.

### Modified Capabilities

None.

## Impact

- `Backend/Core/Domain`, the application database abstraction, and `Backend/External/Persistence` gain entities, EF Core mappings, and a migration; tests cover persistence and domain rules.
- The PostgreSQL schema gains five tables and relationships to existing users.
- No HTTP endpoints, UI, income creation workflow, transfer execution, authorization, membership management, or exchange-rate handling are included. Before exposing financial writes, later workflows must enforce the cross-row category and currency rules described in the design.
