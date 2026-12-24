# Design

## Context

See `proposal.md` for motivation and the delta specs for behavior. Constraints that shape the approach:

- `Transaction` and its movements are separate entities without navigations. A transaction can already be referenced by movements in several ledgers and goals, although no workflow creates such data yet.
- The archived `ledger-transactions` design requires any financial write workflow to check category scope and amount precision, because the database does not.
- Ledger writes coordinate through transaction-scoped PostgreSQL advisory locks: user lock first, then ledger locks in ordinal key order.
- `CursorPage<T>` uses the last item's `Guid` ID as its cursor.

## Goals / Non-Goals

**Goals:**
- Keep shared transactions consistent across ledgers, concurrent requests, and application instances.
- Reuse the existing ledger locking, feature layout, and paging conventions.

**Non-Goals:**
- Same-currency checks, because no operation here links two ledgers.
- A database constraint for one movement per ledger, or any other schema change.

## Decisions

### The transaction is the API resource, under ledgers

Routes are `/api/ledgers/{ledgerId}/transactions` and `/{transactionId}`. Use cases and endpoints live in the existing `Ledgers` folders beside the member operations, with routes and error mapping in `LedgerHttp` and the existing `Tags.Ledgers`. The movement ID is not exposed. `ledgerId` plus `transactionId` identifies one type and category because a transaction has at most one active movement per ledger.

Alternative: expose movements as the resource. Rejected because most fields belong to the transaction, which is the source of truth.

| Error | HTTP |
| --- | --- |
| Inactive actor | 401 |
| Ledger or transaction not found | 404 |
| Missing rights, in this or another affected ledger | 403 |
| Invalid fields, category, or cursor | 400 |

`type` is a number in JSON, like the member role, and nullable in the request so that omitting it is rejected instead of defaulting to Inflow.

### Transaction is the aggregate root for its movements

`Transaction` owns private ledger and goal movement collections, following `Ledger.Members`. It adds a ledger movement, updates its own fields, changes a ledger's type by flipping all active movements, changes one movement's category, and deletes itself with its movements. Movement mutators are `internal`. This keeps the flip and delete rules in one testable place.

Updates and deletions load all active movements, including those of deleted ledgers and goals, so stored data stays consistent.

### Permission rules belong to Ledger

`Ledger` decides whether an actor may record (active member) and whether an actor may change a movement given its creator (Owner, or a Member who created it). `CreatedBy` of the movement in that ledger is the creator; for a goal movement it is the goal movement's `CreatedBy`, checked against the ledger that owns the goal.

The handler checks the ledger in the URL first, giving 404 to nonmembers and 403 to members without rights. If anything other than the category changes, or on deletion, it then calls the `TransactionPermissionService` domain service, which checks every affected, non-deleted ledger. The handler returns 403 when any check fails, including for nonmembership. This 403 reveals that another ledger is involved, but not which one.

The rule that spans several ledgers lives in `Domain/Services`, because no single aggregate owns it.

### Queries check access without loading the ledger

List and get queries that only need to know whether the caller can see the ledger use `ILedgerRepository.ExistsForUserAsync`. It checks membership as well as existence, so nonmembers still get 404.

### Lock every affected ledger

```
create:         lock user --> lock ledger --> check actor, membership, category --> commit
update/delete:  lock user --> discover affected ledger IDs --> lock all in key order
                --> re-read --> check rights --> change --> commit
```

Update and delete follow `DeleteUserCommandHandler`. Discovery uses an untracked projection, so entities are first loaded after the locks are held. The set always includes the ledger in the URL and ledgers that own affected goals. Category-only updates use the same protocol.

All writers of one transaction lock the same ledgers, so they are serialized without a separate transaction lock. This holds because no operation adds a movement to an existing transaction. **A future operation that does so, such as a transfer or goal contribution, must also lock every ledger already affected and re-read afterwards.** Future category deletion or reassignment must lock the category's ledger; changes to system categories need their own protocol.

Alternative: lock the ledger in the URL and then the others. Rejected because two users starting from opposite sides of a transfer could deadlock.

### Retries

- Create has no operation identity, matching ledger creation. A retry after a lost response can create a duplicate, which users can see and delete.
- Update carries the final type rather than a flip command, so replaying it is safe. It refreshes the update audit fields.
- Replayed deletion returns 404.
- Cancellation or failure before commit rolls everything back. There are no external side effects.

### Exact amounts

The domain rejects amounts that `numeric(19,4)` cannot hold exactly, on create and update. Trailing zeros beyond four places are accepted because no value is lost. The precision and scale become shared constants used by both the domain and the EF mapping.

### Storable dates

Npgsql stores `DateTime.MinValue` and `DateTime.MaxValue` as `-infinity` and `infinity`, which are read back without a UTC kind. This is a storage limit, not a business rule, so the create and update validators reject it and the domain does not. The UTC rule belongs to the domain. The update validator does not repeat it, so `Transaction.HasChanges` compares `DateTimeKind` too; otherwise a non-UTC date with unchanged ticks would skip validation. They reject the whole first and last day rather than two exact values, because rounding to microseconds could still reach the limits. No business range is imposed.

### Null characters in text

PostgreSQL text cannot contain a null character. This is a storage limit, not a business rule, so command validators reject it and the domain does not. It covers ledger, transaction, and user text, including the login email because it is used in a query. Categories and goals have no commands yet; theirs must apply the same rule.

### Date-ordered cursor

The list orders by `OccurredAt` descending, then transaction ID descending. The cursor is the ID of the last item, as in every other list, and the view looks up its date to continue from that position. `CursorPage<T>` and the JSON shape do not change.

The lookup includes deleted transactions, so deleting the cursor's transaction does not break the traversal. It is limited to transactions with a movement in the requested ledger; otherwise a caller could use another ledger's transaction ID to work out its date. A cursor that is not found returns 400.

Trade-off: editing the date of the cursor's own transaction moves the traversal, so items can be skipped or repeated until the list is reloaded. This is accepted as rare and harmless.

Alternative: encode the date and ID in an opaque cursor. Rejected because it adds a second cursor type for a single list. Reconsider it if users can choose the sort order.

### Persistence

Map the new navigations on the existing foreign keys with field access and restricted deletes. No migration is expected; `dotnet ef migrations has-pending-model-changes` must confirm it. If it reports changes, stop and review the mapping, because startup migration would fail.

The domain assigns entity IDs, so every `Entity` ID is mapped as never generated. Otherwise EF treats a child added to a loaded aggregate as an existing row and updates it instead of inserting it. This does not change the database schema.

## Risks / Trade-offs

- [Shared-transaction behavior cannot be reached through the API yet] → Cover it with domain and handler tests, and with rows inserted directly in PostgreSQL.
- [A future writer ignores the locking rule] → Record the rule here and in `.agents/persistence.md`.
- [One stale membership blocks changes] → A user without rights in another ledger gets 403; someone with rights in all ledgers must make the change.
- [Sorting by date reads all of a ledger's movements] → Acceptable at expected sizes using the existing `LedgerId` index. Measure before adding a denormalized date or index.
- [Locks on several ledgers increase contention] → Keep the locked section to database work only.
- [Locking is not covered by automated tests] → The solution has no PostgreSQL integration project; run a manual check and report it as such.

## Migration Plan

Deploy the code; no data changes are needed. Rolling back removes the routes and leaves recorded transactions stored. Do not run a version that writes these records without the locking protocol alongside this one.
