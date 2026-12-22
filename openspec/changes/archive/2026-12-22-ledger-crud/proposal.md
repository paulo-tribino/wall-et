# Proposal

## Why

Ledgers and memberships can be persisted, but users cannot manage ledgers and creating a ledger does not establish an Owner. Ledger access and account deletion need coordinated ownership rules so financial data is not exposed to nonmembers or left without an active Owner.

## What Changes

- Add authenticated ledger creation, listing, retrieval, update, and soft deletion, scoped to active membership. Create the ledger and its creator's Owner membership atomically.
- Permit Owners to update and delete ledgers and manage existing memberships; Members have read-only access. Prevent the last active Owner from being removed or demoted.
- On account deletion, retain a surviving Owner, promote the longest-standing remaining Member when needed, or soft-delete the ledger if no other active member remains. Coordinate these changes atomically and protect them against concurrent mutations.
- **BREAKING** Require authentication for account deletion and permit users to delete only their own account; the existing endpoint is anonymous and accepts any user ID.
- Allow Owners to change ledger currency without conversion, including when financial history exists. Retain financial history when a ledger is soft-deleted.
- Coordinate competing writes by affected user and ledger, without a lock shared by all ledgers or unrelated user registrations. Enforce active username and email uniqueness without serializing unrelated accounts.
- Keep command handlers focused on orchestration; place ownership and account-deletion business decisions in domain behavior or domain policies.
- Defer invitations and adding members; role and removal operations apply to existing memberships. No existing ledger data requires backfill.

## Capabilities

### New Capabilities
- `ledger-management`: Authenticated, membership-scoped ledger CRUD and retention behavior.
- `user-account-deletion`: Self-service account deletion and coordination with ledger ownership.

### Modified Capabilities
- `ledger-membership`: Initial ownership, existing membership management, and the active Owner invariant.

## Impact

- Backend domain, application, persistence, presentation, and tests; new ledger endpoints and membership operations.
- User deletion endpoint and handler, authentication checks, and deletion-related tests change behavior.
- Ledger, membership, and user persistence require resource-scoped concurrency coordination, active-record filtering, and review of user uniqueness constraints and any required migration; financial records remain stored on ledger deletion.
- No frontend, invitations, automatic currency conversion, or migration of existing ledger data is in scope.
