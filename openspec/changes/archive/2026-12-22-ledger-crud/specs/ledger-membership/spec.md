# Spec Delta

## ADDED Requirements

### Requirement: Active ledger owner invariant
The system SHALL ensure that every active ledger has at least one active Owner whose user account is active. Creation and ownership-affecting changes SHALL preserve this invariant even under concurrent operations.

#### Scenario: Creation establishes ownership
- **WHEN** a ledger is created successfully
- **THEN** its creator has an active Owner membership in the new ledger

#### Scenario: Simultaneous owner removals
- **WHEN** concurrent requests would remove or demote all Owners of an active ledger
- **THEN** the system rejects or serializes enough requests to retain at least one active Owner

#### Scenario: Ownership changes on unrelated ledgers
- **WHEN** an ownership change is held in its protected transaction
- **AND** another active user changes ownership on a different ledger with no shared affected user or ledger
- **THEN** the unrelated change can complete without waiting for the first transaction to release an application-level ownership lock

### Requirement: Membership visibility
The system SHALL allow an active Owner or Member to list active memberships of their active ledger and SHALL exclude deleted memberships and deleted users.

#### Scenario: Member lists memberships
- **WHEN** an active Member lists memberships of their ledger
- **THEN** the system returns its active memberships and their roles

#### Scenario: Removed membership
- **WHEN** a membership is removed
- **THEN** it no longer appears in the active membership list or grants ledger access

### Requirement: Owner manages existing membership roles
The system SHALL allow an active Owner to change an existing active membership between Owner and Member, except that the last active Owner SHALL NOT be demoted.

#### Scenario: Promote a Member
- **WHEN** an Owner promotes an active Member to Owner
- **THEN** the membership's role becomes Owner and update audit information is recorded

#### Scenario: Demote the last Owner
- **WHEN** an Owner attempts to demote the only active Owner
- **THEN** the system rejects the request and leaves the membership unchanged

#### Scenario: Member attempts role change
- **WHEN** a Member attempts to change any membership's role
- **THEN** the system rejects the request without changing any membership

### Requirement: Owner removes existing members
The system SHALL allow an active Owner to remove an existing active membership by soft deletion, except that the last active Owner SHALL NOT be removed through membership management.

#### Scenario: Remove a Member
- **WHEN** an Owner removes an active Member
- **THEN** the membership is marked deleted and that user loses access to the ledger

#### Scenario: Remove the last Owner
- **WHEN** an Owner attempts to remove the only active Owner through membership management
- **THEN** the system rejects the request and leaves the membership unchanged

#### Scenario: Member attempts removal
- **WHEN** a Member attempts to remove a membership
- **THEN** the system rejects the request without changing any membership

### Requirement: Account deletion ends memberships
The system SHALL end the deleted account's memberships without granting further access and SHALL retain membership audit history while applying the account deletion ownership rules.

#### Scenario: Membership after account deletion
- **WHEN** a user account is deleted
- **THEN** its memberships no longer grant access or count as active ownership
- **AND** their audit history remains stored
