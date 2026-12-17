# goal-transactions Specification

## Purpose

Represent ledger-owned financial goals and transaction-linked goal movements as a foundation for future transfers.

## Requirements

### Requirement: Goal records
The system SHALL persist goals with an ID, a name, an optional description, a positive target amount with four fractional places of storage precision, an optional calendar target date, and a required reference to an existing ledger.

#### Scenario: Goal round trip
- **WHEN** a goal with a name, description, target amount `123.4567`, target date, and existing ledger is saved and reloaded
- **THEN** its ID, name, description, target amount, target date, and ledger reference are retained

#### Scenario: Optional goal fields
- **WHEN** a goal without a description or target date is saved and reloaded
- **THEN** its description and target date remain absent

#### Scenario: Unknown goal ledger
- **WHEN** a goal references a nonexistent ledger
- **THEN** persistence rejects it

#### Scenario: Non-positive target amount
- **WHEN** a goal with a target amount of zero or less is created through the domain or saved
- **THEN** the domain or persistence respectively rejects it

### Requirement: Goal text validation
The system SHALL require a non-whitespace goal name of at most 100 characters and SHALL allow an optional description of at most 500 characters.

#### Scenario: Valid text boundaries
- **WHEN** a goal is created with a 100-character non-whitespace name and a 500-character description
- **THEN** domain validation accepts the text

#### Scenario: Invalid goal name
- **WHEN** a goal is created with a null, empty, whitespace-only, or over-100-character name
- **THEN** domain validation rejects it

#### Scenario: Overlong goal description
- **WHEN** a goal is created with a description longer than 500 characters
- **THEN** domain validation rejects it

### Requirement: Goal movement records
The system SHALL persist goal movements linking an existing goal and transaction, with a type of Inflow or Outflow and an optional category reference.

#### Scenario: Categorized inflow
- **WHEN** an Inflow movement referencing an existing goal, transaction, and category is saved and reloaded
- **THEN** its goal, transaction, category, and type are retained

#### Scenario: Uncategorized outflow
- **WHEN** an Outflow movement referencing an existing goal and transaction without a category is saved and reloaded
- **THEN** its goal, transaction, and type are retained and its category remains absent

#### Scenario: Unknown movement references
- **WHEN** a goal movement references a nonexistent goal, transaction, or non-null category
- **THEN** persistence rejects it

#### Scenario: Unsupported movement type
- **WHEN** a goal movement is created through the domain with a type other than Inflow or Outflow
- **THEN** domain validation rejects it; direct database writes are not restricted to these values

### Requirement: Shared transaction representation
The system SHALL allow a ledger movement and a goal movement to reference the same transaction and its single amount.

#### Scenario: Ledger-to-goal representation
- **WHEN** a ledger Outflow movement and a goal Inflow movement reference the same transaction
- **THEN** both movements retain the same transaction reference and share its amount

### Requirement: Goal and goal movement audit information
The system SHALL persist creation, update, and deletion audit fields for each goal and goal movement, consistent with the existing entity audit model.

#### Scenario: Audit fields survive persistence
- **WHEN** a goal or goal movement with populated audit fields is saved and reloaded
- **THEN** its creation, update, and deletion timestamps and actor IDs are retained

### Requirement: Referenced records are protected from deletion
The system SHALL restrict deletion of a ledger, goal, transaction, or category while it is referenced by a goal or goal movement.

#### Scenario: Deleting a referenced record
- **WHEN** a referenced ledger, goal, transaction, or category is physically deleted
- **THEN** persistence rejects the deletion instead of cascading to goals or goal movements
