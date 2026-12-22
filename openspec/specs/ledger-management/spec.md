# ledger-management Specification

## Purpose

Let authenticated users manage their ledgers while limiting access to active ledger members.

## Requirements

### Requirement: Independent writes do not share global coordination
The system SHALL allow unrelated users and ledgers to make progress independently without a lock shared by every ledger or unrelated account registrations.

#### Scenario: Unrelated ledger writes
- **WHEN** a ledger write is held in its protected transaction
- **AND** another active user writes a different ledger with no shared affected user or ledger
- **THEN** the unrelated ledger write can complete without waiting for the first transaction to release an application-level ownership lock

#### Scenario: Registration during a ledger write
- **WHEN** a ledger write is held in its protected transaction
- **AND** a registration has no username or email conflict
- **THEN** the registration can complete without waiting for that ledger transaction's ownership coordination

### Requirement: Authenticated ledger operations
The system SHALL require an authenticated, active user for ledger and membership operations and SHALL derive the acting user from the authenticated identity rather than client-supplied actor IDs.

#### Scenario: Anonymous request
- **WHEN** an unauthenticated client requests a ledger operation
- **THEN** the system rejects the request without disclosing ledger data or changing state

#### Scenario: Deleted account with an unexpired token
- **WHEN** a deleted user presents an otherwise valid access token for a ledger operation
- **THEN** the system rejects the request without disclosing ledger data or changing state

### Requirement: Ledger creation
The system SHALL let an active user create a ledger with a valid name, optional description, and currency and SHALL atomically create an active Owner membership for that user.

#### Scenario: Creator becomes Owner
- **WHEN** an active user creates a valid ledger
- **THEN** the ledger and the creator's Owner membership are both persisted
- **AND** the ledger is available to that user

#### Scenario: Creation fails
- **WHEN** validation or persistence of the ledger or initial membership fails
- **THEN** neither the ledger nor its initial membership is persisted

### Requirement: Membership-scoped ledger reads
The system SHALL list only active ledgers for which the caller has an active membership and SHALL allow an active Owner or Member to retrieve such a ledger by ID.

#### Scenario: Listing ledgers
- **WHEN** a user lists ledgers
- **THEN** the result includes their active ledgers and excludes ledgers where they are not an active member or the ledger is deleted

#### Scenario: Retrieve as a Member
- **WHEN** an active Member retrieves their active ledger
- **THEN** the system returns its ledger details

#### Scenario: Nonmember requests a ledger
- **WHEN** a user who is not an active member requests a ledger by ID
- **THEN** the system returns the same not-found response as for an unknown ledger and does not disclose its existence

### Requirement: Owner-only ledger updates
The system SHALL allow an active Owner to update the name, description, and currency of an active ledger using the ledger's existing field validation rules; an active Member SHALL NOT update it.

#### Scenario: Owner updates a ledger
- **WHEN** an Owner submits valid updates to their active ledger
- **THEN** the changes and update audit information are persisted

#### Scenario: Invalid update
- **WHEN** an Owner submits invalid ledger fields
- **THEN** the system rejects the update without changing the ledger

#### Scenario: Member attempts an update
- **WHEN** a Member attempts to update their ledger
- **THEN** the system rejects the operation without changing the ledger

### Requirement: Currency changes retain amounts
The system SHALL allow an Owner to change a ledger's currency even when financial history exists, without converting or changing stored amounts.

#### Scenario: Currency changed with history
- **WHEN** an Owner changes the currency of a ledger with existing financial records
- **THEN** the ledger shows the new currency and existing numeric amounts remain unchanged

### Requirement: Owner-only soft deletion
The system SHALL allow an active Owner to soft-delete their ledger, retain its financial history and audit information, and exclude the deleted ledger from subsequent ledger and membership operations.

#### Scenario: Owner deletes a ledger with history
- **WHEN** an Owner deletes an active ledger with financial records
- **THEN** the ledger is marked deleted and its financial records remain stored
- **AND** the deleted ledger is no longer returned or accessible through ledger and membership operations

#### Scenario: Member attempts deletion
- **WHEN** a Member attempts to delete their ledger
- **THEN** the system rejects the operation and leaves the ledger unchanged

### Requirement: Concealment for nonmember operations
For any ledger-specific read or mutation, the system SHALL return the same not-found response for an unknown ledger and a ledger for which the caller lacks an active membership.

#### Scenario: Nonmember attempts mutation
- **WHEN** a nonmember attempts to update, delete, or manage membership of a ledger by ID
- **THEN** the system returns the same not-found response as for an unknown ledger
- **AND** no ledger or membership state changes
