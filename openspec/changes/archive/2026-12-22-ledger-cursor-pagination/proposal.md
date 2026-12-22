# Proposal

## Why

The ledger and membership lists are unbounded and unordered, and the user list uses page numbers. All list reads need one approach: cursor pages ordered by ID. The user reads are also anonymous and expose email addresses.

## What Changes

- Cursor pagination for `GET /api/users`, `GET /api/ledgers`, and `GET /api/ledgers/{ledgerId}/members`, with optional `pageSize` and `cursor` query parameters.
- Order every list by ID (version 7), ascending. The cursor is the last returned ID.
- **BREAKING** All three return `items`, `pageSize`, `hasNextPage`, and `nextCursor`. The user list loses `page`, `totalCount`, and `hasPreviousPage`.
- **BREAKING** `GET /api/users` and `GET /api/users/{id}` require an authenticated, active user. Registration stays anonymous.
- Cursor pages become the only way views return lists; the offset `PagedList<T>` is removed.

Out of scope: previous-page navigation, total counts, filtering, search, client-selected sorting, roles, and restricting which users or fields an authenticated user can see.

## Capabilities

### New Capabilities
- `cursor-pagination`: Bounded, ID-ordered cursor pages for every list.
- `user-read-access`: Who may read user accounts.

### Modified Capabilities

None. The ledger list behavior is still in the unarchived `ledger-crud` change; its access rules are unchanged.

## Impact

- Application: the three list queries, the user-by-ID query, validators, handlers, `ILedgerView`, `IUserView`, a new page type.
- Persistence: `LedgerView`, `UserView`. No schema change or migration.
- Presentation: the three list endpoints and the user-by-ID endpoint.
- Docs and tests: `Backend/README.md`, `.agents/persistence.md`, unit tests, PostgreSQL verification.
- Depends on the `ledger-crud` implementation, which should be committed and archived first.
