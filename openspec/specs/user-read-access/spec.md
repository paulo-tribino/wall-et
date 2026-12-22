# user-read-access Specification

## Purpose

Limit reading of user accounts to authenticated users whose own account is still active.

## Requirements

### Requirement: Authenticated user reads
The system SHALL require an authenticated, active user to list users or retrieve a user by ID.

#### Scenario: Anonymous request
- **WHEN** an unauthenticated client lists users or retrieves one
- **THEN** the system responds unauthorized and discloses no account data

#### Scenario: Deleted account with an unexpired token
- **WHEN** a deleted user presents an otherwise valid access token
- **THEN** the system responds unauthorized and discloses no account data

#### Scenario: Active user reads another account
- **WHEN** an active user lists users or retrieves another active user
- **THEN** the system returns the account data

### Requirement: Registration stays anonymous
The system SHALL allow account registration without authentication.

#### Scenario: New visitor registers
- **WHEN** an unauthenticated client submits a valid registration
- **THEN** the account is created
