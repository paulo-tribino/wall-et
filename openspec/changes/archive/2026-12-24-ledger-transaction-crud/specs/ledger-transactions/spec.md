# Spec Delta

## ADDED Requirements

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
