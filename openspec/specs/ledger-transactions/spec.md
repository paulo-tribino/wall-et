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

### Requirement: Exact transaction amounts
The system SHALL reject a transaction amount that has a nonzero digit beyond four decimal places or more than 15 integer digits, instead of rounding it.

#### Scenario: Largest precision accepted
- **WHEN** a transaction is created or updated with amount `123.4567`
- **THEN** exactly `123.4567` is stored

#### Scenario: Excess precision
- **WHEN** a transaction is created or updated with amount `0.00001` or `123.45678`
- **THEN** domain validation rejects it

#### Scenario: Amount too large
- **WHEN** a transaction is created or updated with an amount of `1000000000000000` or more
- **THEN** domain validation rejects it

### Requirement: Storable transaction dates
The system SHALL reject a transaction date and time that is not UTC or that falls on the first or last supported day, `0001-01-01` or `9999-12-31`, because the limits of that range are stored as infinity instead of a date. Any other past or future date SHALL be accepted.

#### Scenario: Date at the limit of the range
- **WHEN** a transaction is submitted for creation or update with a date and time on `0001-01-01` or `9999-12-31`
- **THEN** the system returns a bad request and saves nothing

#### Scenario: Ordinary past or future date
- **WHEN** a transaction is submitted for creation or update with any other UTC date and time
- **THEN** the system accepts the date

### Requirement: One active movement per ledger
The system SHALL allow at most one active movement of a transaction in the same ledger when movements are added through the domain; direct database writes are not restricted.

#### Scenario: Second movement in the same ledger
- **WHEN** a movement is added for a ledger that already has an active movement of the transaction
- **THEN** domain validation rejects it

#### Scenario: Movement in a different ledger
- **WHEN** a movement is added for a ledger without an active movement of the transaction
- **THEN** both movements reference the same transaction
