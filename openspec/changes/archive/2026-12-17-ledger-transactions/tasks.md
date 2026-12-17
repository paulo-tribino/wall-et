# Tasks

## 1. Domain model

- [x] 1.1 Add audited `Ledger` and `LedgerMember` entities and Owner/Member roles; verify with unit tests for IDs, audit fields, role values, and ledger/member relationships.
- [x] 1.2 Add the audited `Category` entity with an optional ledger reference; verify system and ledger-specific cases and audit behavior with unit tests.
- [x] 1.3 Add audited `Transaction` and `LedgerMovement` entities with the agreed amount, timestamp, optional category, and Inflow/Outflow types; verify values, audit behavior, and multi-movement representation with unit tests.

## 2. Persistence and schema

- [x] 2.1 Register the five sets in the application and persistence contexts, add table-name constants and EF configurations, and verify the resulting EF model exposes all five entities and relationships.
- [x] 2.2 Configure `numeric(19,4)`, UTC transaction timestamps, bounded fields, and positive amounts; verify the EF model metadata includes the mappings and amount check. Validate currency format, roles, and movement types in the domain.
- [x] 2.3 Configure foreign keys, restrictive physical deletion, and the partial unique active-member index; verify the EF model metadata includes the relationships and index.
- [x] 2.4 Generate and check in an EF migration and updated snapshot for the five tables; verify applying it to a database with existing users preserves those rows and creates the expected schema.
- [x] 2.5 Verify PostgreSQL rejects non-positive amounts with persistence tests against the migrated database; currency format, roles, and movement types are validated in the domain instead.
- [x] 2.6 Verify valid and missing references, duplicate active membership, historical membership, restoration conflicts, and restricted deletes with PostgreSQL persistence tests against the migrated database.

## 3. Persistence integration

- [x] 3.1 Add PostgreSQL-backed round-trip tests for all five entities, all audit fields, both roles and movement types, nullable categories, system and ledger-specific categories, four-decimal amounts, and UTC timestamps; verify they pass on the migrated database.
- [x] 3.2 Test one transaction with movements in two same-currency ledgers and independent optional categories; verify both movements reference the same transaction and amount without adding a transfer workflow.
- [x] 3.3 Test migration rollback on a disposable database and reapply it; verify new tables are removed and recreated while existing user and refresh-token data remains intact.
- [x] 3.4 Document how to run the PostgreSQL persistence tests and verify the full backend test suite and documented commands run successfully.
