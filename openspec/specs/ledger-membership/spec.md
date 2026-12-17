# ledger-membership Specification

## Purpose

Provide persistent ledgers and user memberships as the foundation for organizing financial activity.

## Requirements

### Requirement: Ledger records
The system SHALL persist ledgers with an ID, name, description, and three-letter ISO 4217 currency code.

#### Scenario: Ledger currency is retained
- **WHEN** a ledger with name, description, and currency code `EUR` is saved and reloaded
- **THEN** its ID, name, description, and currency code are retained

### Requirement: Ledger member records
The system SHALL persist ledger memberships linking an existing user to an existing ledger with a role of Owner or Member.

#### Scenario: Membership round trip
- **WHEN** a membership for a user, a ledger, and the Owner role is saved and reloaded
- **THEN** it retains the linked user, ledger, and role

#### Scenario: Membership requires existing references
- **WHEN** a membership refers to a nonexistent user or ledger
- **THEN** persistence rejects the membership

#### Scenario: Unsupported member role
- **WHEN** a membership is created through the domain with a role other than Owner or Member
- **THEN** domain validation rejects it; direct database writes are not restricted to these values

### Requirement: Audit information for ledgers and memberships
The system SHALL persist an ID and creation, update, and deletion audit fields for each ledger and membership, consistent with the existing entity audit model.

#### Scenario: Audit fields survive persistence
- **WHEN** a ledger or membership with populated audit fields is saved and reloaded
- **THEN** its audit fields are retained
