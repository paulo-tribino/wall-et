# transaction-categories Specification

## Purpose

Represent system and ledger-specific categories that can classify individual ledger movements.

## Requirements

### Requirement: Category scope
The system SHALL persist categories with an ID, a name, and a nullable ledger reference. A null ledger identifies a system category; a non-null ledger identifies a category belonging to that ledger.

#### Scenario: System category
- **WHEN** a category without a ledger is saved and reloaded
- **THEN** it retains its name and has no ledger reference

#### Scenario: Ledger-specific category
- **WHEN** a category referring to an existing ledger is saved and reloaded
- **THEN** it retains the ledger reference and name

#### Scenario: Unknown category ledger
- **WHEN** a category references a nonexistent ledger
- **THEN** persistence rejects the category

### Requirement: Optional movement category
The system SHALL permit each ledger movement to reference one category or no category.

#### Scenario: Uncategorized movement
- **WHEN** a movement without a category is saved and reloaded
- **THEN** its category remains absent

#### Scenario: Categorized movement
- **WHEN** a movement referencing an existing category is saved and reloaded
- **THEN** its category reference is retained

#### Scenario: Unknown movement category
- **WHEN** a movement references a nonexistent category
- **THEN** persistence rejects the movement

### Requirement: Category audit information
The system SHALL persist an ID and creation, update, and deletion audit fields for each category, consistent with the existing entity audit model.

#### Scenario: Category audit fields survive persistence
- **WHEN** a category with populated audit fields is saved and reloaded
- **THEN** its audit fields are retained
