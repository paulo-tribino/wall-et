# ledger-transactions Specification

## Purpose

Provide persistent financial transactions and ledger movements as the foundation for recording income and future transfers.

## Requirements

### Requirement: Transaction records
The system SHALL persist transactions with an ID, description, positive decimal amount with four fractional places of storage precision, and transaction date and time.

#### Scenario: Transaction round trip
- **WHEN** a transaction with description, amount `123.4567`, and date and time is saved and reloaded
- **THEN** its ID, description, amount, and date and time are retained

#### Scenario: Non-positive amount
- **WHEN** a transaction with an amount of zero or less is saved
- **THEN** persistence rejects it

### Requirement: Ledger movement records
The system SHALL persist movements linking an existing transaction and an existing ledger with a type of Inflow or Outflow.

#### Scenario: Inflow movement
- **WHEN** an Inflow movement referencing an existing transaction and ledger is saved and reloaded
- **THEN** its transaction, ledger, and type are retained

#### Scenario: Outflow movement
- **WHEN** an Outflow movement referencing an existing transaction and ledger is saved and reloaded
- **THEN** its transaction, ledger, and type are retained

#### Scenario: Unknown movement references
- **WHEN** a movement references a nonexistent transaction or ledger
- **THEN** persistence rejects it

#### Scenario: Unsupported movement type
- **WHEN** a movement is created through the domain with a type other than Inflow or Outflow
- **THEN** domain validation rejects it; direct database writes are not restricted to these values

### Requirement: Multiple movements per transaction
The system SHALL support a transaction being associated with movements in multiple ledgers while retaining a single transaction amount.

#### Scenario: Two-ledger representation
- **WHEN** a transaction is associated with an Outflow movement in one ledger and an Inflow movement in another ledger with the same currency
- **THEN** both movements reference the same transaction and its amount

### Requirement: Transaction and movement audit information
The system SHALL persist an ID and creation, update, and deletion audit fields for each transaction and movement, consistent with the existing entity audit model.

#### Scenario: Audit fields survive persistence
- **WHEN** a transaction or movement with populated audit fields is saved and reloaded
- **THEN** its audit fields are retained
