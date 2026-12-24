# Proposal

## Why

Transactions and ledger movements can be stored, but no API can create or read them. Ledger members need to record, review, correct, and remove inflows and outflows.

## What Changes

- Add create, list, get, update, and delete operations under `/api/ledgers/{ledgerId}/transactions`. Creating one saves a transaction and then its ledger movement atomically.
- Let every active member read and create. Members change or delete only what they created; Owners can change or delete anything in their ledger.
- Treat the transaction as the source of truth: amount, description, and date changes appear in every movement that uses it, a type change flips every movement, and deletion removes the transaction with all its movements. The category stays specific to one movement.
- Require edit rights in every affected ledger for changes that reach other ledgers.
- List transactions by date, newest first, using the last item's ID as the cursor like every other list. Existing lists keep their order and JSON shape.
- Reject amounts that cannot be stored exactly instead of letting the database round them.
- Reject dates that PostgreSQL would store as infinity.
- Fix two existing defects found during review: text containing a null character returned 500 instead of 400 in every free-text field, and a child added to a loaded aggregate failed on save.

Out of scope: creating transfers, goal movement endpoints, category management, balances, list filters, and idempotency keys.

## Capabilities

### New Capabilities

- `ledger-transaction-management`: Recording, reading, changing, and deleting the inflows and outflows of a ledger, including access rules and effects on shared transactions.

### Modified Capabilities

- `cursor-pagination`: Allow a list to use a date-based order; ledger transactions are the first such list.
- `ledger-transactions`: Reject amounts that cannot be stored exactly, and limit a transaction to one active movement per ledger.

## Impact

- API: five new authenticated routes under ledgers.
- Code: `Transaction`, `LedgerMovement`, `GoalMovement`, and `Ledger` domain behavior; ledger use cases and endpoints; new repositories and a view.
- Database: no schema change expected.
- Documentation: `Backend/README.md` and the paging rule in `.agents/persistence.md`.
