# user-account-deletion Specification

## Purpose

Enable secure self-service account deletion without leaving active ledgers ownerless.

## Requirements

### Requirement: Self-service account deletion
The system SHALL require authentication for account deletion and SHALL permit a user to delete only their own account, identified from the authenticated identity.

#### Scenario: Anonymous deletion request
- **WHEN** an unauthenticated client requests account deletion
- **THEN** the system rejects the request without changing account or ledger state

#### Scenario: Deleting another user's account
- **WHEN** an authenticated user requests deletion of a different user ID
- **THEN** the system rejects the request without changing account or ledger state

#### Scenario: Deleting own account
- **WHEN** an authenticated active user requests deletion of their own account
- **THEN** the system soft-deletes the account after applying the ledger ownership rules

### Requirement: Account updates coordinate with deletion
The system SHALL prevent a concurrent profile or password update from restoring a deleted account or overwriting its deletion audit information.

#### Scenario: Deletion completes before an update
- **WHEN** account deletion commits before a competing update of that account
- **THEN** the update is rejected because the account is inactive
- **AND** the account remains deleted

#### Scenario: Update completes before deletion
- **WHEN** a profile or password update commits before deletion of the same account
- **THEN** deletion preserves the committed update while marking the account deleted

#### Scenario: Unrelated accounts update independently
- **WHEN** an account update is held in its protected transaction
- **AND** a different account is updated without sharing any affected resource
- **THEN** the unrelated update can complete without waiting for the first account's coordination lock

### Requirement: Account deletion preserves ledger ownership
For each active ledger belonging to the account being deleted, the system SHALL preserve a remaining active Owner, promote a remaining active Member if necessary, or soft-delete the ledger if no other active member remains.

#### Scenario: Another Owner remains
- **WHEN** a user deletes their account and another active Owner remains on a ledger
- **THEN** the ledger remains active and the other Owner retains ownership

#### Scenario: Members remain but no Owner remains
- **WHEN** a user deletes their account and only active Members remain on a ledger
- **THEN** the ledger remains active and the longest-standing remaining Member becomes an Owner

#### Scenario: Longest-standing members joined at the same time
- **WHEN** the earliest membership creation time is shared by multiple eligible Members
- **THEN** the system chooses exactly one Owner using a deterministic membership-ID tie-breaker

#### Scenario: No other active member remains
- **WHEN** a user deletes their account and no other active member remains on a ledger
- **THEN** the ledger is soft-deleted and its financial history remains stored

#### Scenario: Deleted memberships and users are ineligible
- **WHEN** determining surviving members or an Owner for account deletion
- **THEN** memberships marked deleted and users marked deleted are not counted or selected

### Requirement: Atomic account and ledger transition
The system SHALL apply account deletion and all affected ledger and membership changes atomically and coordinate them with concurrent ledger and membership changes.

#### Scenario: Failure across multiple ledgers
- **WHEN** a required account, membership, or ledger update fails during account deletion
- **THEN** the account and all affected ledger and membership changes remain unchanged

#### Scenario: Concurrent ownership changes
- **WHEN** account deletion overlaps with another ownership or membership mutation
- **THEN** successful operations leave every active ledger with at least one active Owner

#### Scenario: Overlapping account deletions
- **WHEN** two accounts belonging to overlapping ledgers are deleted concurrently
- **THEN** each successful deletion is atomic and every remaining active ledger has an active Owner
