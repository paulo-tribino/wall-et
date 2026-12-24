# ledger-transaction-management Specification

## Purpose

Let ledger members record, review, correct, and delete the inflows and outflows of their ledgers while keeping shared transactions consistent.

## Requirements

### Requirement: Access to ledger transactions
The system SHALL require an authenticated, active user for every ledger transaction operation and SHALL return the same not-found response for an unknown ledger, a deleted ledger, and a ledger where the caller has no active membership.

#### Scenario: Anonymous or deleted user
- **WHEN** an unauthenticated client or a deleted user with an unexpired token requests a ledger transaction operation
- **THEN** the system rejects the request as unauthorized without disclosing data or changing state

#### Scenario: Nonmember
- **WHEN** a user without an active membership requests any transaction operation on a ledger
- **THEN** the system returns the same not-found response as for an unknown ledger and changes nothing

### Requirement: Transaction creation
The system SHALL let any active member record a transaction in the ledger with a description, amount, UTC date and time, type of Inflow or Outflow, and optional category. The transaction and its ledger movement SHALL be saved atomically, and the response SHALL contain the transaction ID.

#### Scenario: Member records an outflow
- **WHEN** an active Member submits a valid Outflow
- **THEN** the transaction and its movement in that ledger are both saved with the Member as creator
- **AND** the transaction ID is returned

#### Scenario: Invalid data
- **WHEN** a member submits a description that is missing, too long, or contains a null character, an invalid amount, a date that is not UTC or not storable, or a missing or unsupported type
- **THEN** the system returns a bad request and saves neither record

#### Scenario: Repeated creation
- **WHEN** a client submits the same creation request twice
- **THEN** the system records two separate transactions

### Requirement: Category eligibility
When a category is assigned, the system SHALL accept only an existing, non-deleted category that is system-wide or belongs to the same ledger. An update that leaves the category unchanged SHALL NOT fail because of that category.

#### Scenario: Eligible category
- **WHEN** a member assigns a system category or a category of the same ledger
- **THEN** the system saves the category on the ledger's movement

#### Scenario: Ineligible category
- **WHEN** a member assigns an unknown or deleted category, or one from another ledger
- **THEN** the system returns the same bad request in each case and changes nothing

#### Scenario: Unchanged category
- **WHEN** a permitted user updates a transaction and keeps its current category, which has since been deleted
- **THEN** the update succeeds

### Requirement: Transaction reads
The system SHALL let any active member list the ledger's transactions and retrieve one by ID. Each result SHALL contain the transaction's ID, description, amount, and date, this ledger's type and category, and the ID of the user who recorded it in this ledger.

#### Scenario: Retrieve a transaction
- **WHEN** an active member requests a transaction with an active movement in the ledger
- **THEN** the system returns its details with that ledger's type and category

#### Scenario: Transaction not in the ledger
- **WHEN** a member requests a transaction that is unknown, deleted, or has no active movement in the ledger
- **THEN** the system returns a not-found response

#### Scenario: Shared transaction in a list
- **WHEN** a member lists a ledger containing a transaction shared with another ledger
- **THEN** it appears once, with this ledger's type and category and nothing about the other ledger

### Requirement: Change permissions
The system SHALL let an Owner update or delete any transaction in the ledger and SHALL let a Member update or delete only transactions they recorded in that ledger.

#### Scenario: Member changes their own transaction
- **WHEN** a Member updates or deletes a transaction they recorded
- **THEN** the system applies the change

#### Scenario: Member changes another user's transaction
- **WHEN** a Member updates or deletes a transaction recorded by someone else
- **THEN** the system returns a forbidden response and changes nothing

#### Scenario: Owner changes a Member's transaction
- **WHEN** an Owner updates or deletes a transaction recorded by a Member
- **THEN** the system applies the change

### Requirement: Transaction updates
The system SHALL replace the description, amount, date, type, and category on update, using the same validation as creation, and SHALL record who made the change. Omitting the category SHALL clear it.

#### Scenario: Shared details change
- **WHEN** a permitted user changes the amount, description, or date of a transaction used by several movements
- **THEN** every ledger and goal using it sees the new values

#### Scenario: Category change stays local
- **WHEN** a permitted user changes only the category
- **THEN** only this ledger's movement changes

#### Scenario: Invalid update
- **WHEN** a permitted user submits an invalid value
- **THEN** the system returns a bad request and changes nothing

#### Scenario: Repeated update
- **WHEN** the same update is submitted twice
- **THEN** the resulting values are the same as after the first update

### Requirement: Type changes flip all movements
When an update changes this ledger's movement type, the system SHALL invert the type of every other active movement of the transaction, including goal movements, in the same operation.

#### Scenario: Transfer direction reversed
- **WHEN** a permitted user changes the Outflow side of a transfer to Inflow
- **THEN** the other side changes from Inflow to Outflow

#### Scenario: Same type submitted
- **WHEN** an update submits the type the movement already has
- **THEN** no movement type changes

### Requirement: Transaction deletion
The system SHALL soft-delete a transaction together with all its active ledger and goal movements atomically, retaining the records and their audit information.

#### Scenario: Shared transaction deleted
- **WHEN** a permitted user deletes a transaction used by several movements
- **THEN** it no longer appears in any ledger, and its goal movements are also deleted
- **AND** the stored records remain with deletion audit information

#### Scenario: Repeated deletion
- **WHEN** a user deletes a transaction that is already deleted
- **THEN** the system returns a not-found response

### Requirement: Rights in every affected ledger
The system SHALL reject as forbidden a deletion, or an update of amount, description, date, or type, unless the caller could change the movement in every non-deleted ledger that the transaction affects. A goal movement SHALL count toward the ledger that owns the goal.

#### Scenario: Missing rights in another ledger
- **WHEN** a user may change a transaction in one ledger but not its movement in another affected ledger
- **THEN** the system returns a forbidden response and changes nothing in either ledger

#### Scenario: Category-only change
- **WHEN** the same user changes only the category of the movement they may change
- **THEN** the system applies the change

#### Scenario: Affected ledger is deleted
- **WHEN** the only ledger where the user lacks rights has been deleted
- **THEN** the change succeeds and also applies to that ledger's stored movement

### Requirement: Concurrent changes stay consistent
The system SHALL apply competing changes to the same transaction one at a time, across application instances, and SHALL check permissions against the state in effect when the change is applied.

#### Scenario: Competing type changes
- **WHEN** two users change a shared transaction through different ledgers at the same time
- **THEN** the final state matches applying one change after the other, and the two sides of a transfer keep opposite types

#### Scenario: Update races with deletion
- **WHEN** a transaction is deleted before a competing update is applied
- **THEN** the update returns a not-found response and the transaction stays deleted

#### Scenario: Membership removed during a change
- **WHEN** a user's membership ends before their change is applied
- **THEN** the change is rejected
