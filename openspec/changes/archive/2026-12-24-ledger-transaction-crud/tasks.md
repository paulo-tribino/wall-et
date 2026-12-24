# Tasks

## 1. Domain

- [x] 1.1 Add shared amount precision and scale constants, exact-amount validation, and its error to `Transaction`; use the constants in `TransactionConfiguration`. Verify `TransactionTests` cover `123.4567`, trailing zeros, excess precision, the largest value, and overflow.
- [x] 1.2 Make `Transaction` the root of its ledger and goal movements, with methods to add a ledger movement, update, change type, change category, and delete. Verify domain tests cover one movement per ledger, flipping both movement kinds, unchanged type, category isolation, delete propagation, invalid input leaving state unchanged, and audit fields.
- [x] 1.3 Add record and change permission rules to `Ledger`, with transaction not-found and forbidden errors. Verify `LedgerTests` cover Owner, creator, other Member, nonmember, and a deleted ledger.

## 2. Pagination

- [x] 2.1 Keep `CursorPage<T>` and `ToCursorPageAsync` unchanged, with the last item's ID as the cursor for every list. Verify `CursorPageTests` pass.
- [x] 2.2 Look up the cursor's date within the ledger, including deleted transactions, and add an invalid-cursor error. Verify against PostgreSQL that a deleted cursor transaction still works and that unknown and foreign cursors return the same 400.
- [x] 2.3 Update the paging rule in `.agents/persistence.md` for date-ordered lists. Verify it matches the implementation.

## 3. Persistence

- [x] 3.1 Map the transaction navigations with field access and restricted deletes. Verify `dotnet ef migrations has-pending-model-changes --project External/Persistence --startup-project WebApi` reports none.
- [x] 3.2 Add the transaction and category repositories and the multi-ledger load on `ILedgerRepository`, one query per method, and register them. Verify against PostgreSQL that affected ledgers include goal-owning ledgers and that category lookup excludes deleted and foreign categories.
- [x] 3.3 Add `ILedgerTransactionView`, its implementation, and `LedgerTransactionDto`. Verify against PostgreSQL the order, equal dates across pages, exclusion of deleted rows and nonmembers, and that the SQL uses `LIMIT`.

## 4. Create and read

- [x] 4.1 Add the `CreateLedgerTransaction` command, validator, handler, and endpoint. Verify separate handler and validator test files cover success, inactive actor, nonmember, invalid fields, and ineligible category, with no commit on failure.
- [x] 4.2 Add the `GetLedgerTransaction` query, validator, handler, and endpoint. Verify separate handler and validator test files cover success, inactive actor, unknown ledger, and unknown transaction.
- [x] 4.3 Add the `GetLedgerTransactions` query, validator, handler, and endpoint. Verify separate handler and validator test files cover page sizes 0, 1, 100, and 101, a cursor outside the ledger, inactive actor, and unknown ledger.
- [x] 4.4 Document the three routes, access, order, cursor, and duplicate-on-retry behavior in `Backend/README.md`. Verify the documented requests work.

## 5. Update and delete

- [x] 5.1 Add the `UpdateLedgerTransaction` command, validator, handler, and endpoint. Verify separate handler and validator test files cover each permission case, rights missing in another ledger, a category-only change, an unchanged deleted category, a deleted affected ledger, and ledger locks requested in key order after the user lock.
- [x] 5.2 Add the `DeleteLedgerTransaction` command, validator, handler, and endpoint. Verify separate handler and validator test files cover each permission case, rights missing in another ledger, repeated deletion, and lock order.
- [x] 5.3 Document both routes and their effect on shared transactions in `Backend/README.md`, and add the locking rule for future movement writers to `.agents/persistence.md`. Verify they match the specs.

## 6. Integration

- [x] 6.1 Run `dotnet build wall-et.sln` and `dotnet test wall-et.sln` from `Backend/`; record results.
- [x] 6.2 Against a disposable PostgreSQL 18 database, call all five routes as Owner, Member, nonmember, and anonymous; verify status codes and stored rows.
- [x] 6.3 In that database, insert a transaction shared by two ledgers and a goal; verify shared edits, flipping, deletion, and the 403 for missing rights.
- [x] 6.4 In that database, run competing updates from both ledgers and an update against a deletion; verify no deadlock, opposite types, and a final state matching one order. Record that this check is manual.

## 7. Review follow-up

- [x] 7.1 Reject dates on the first and last supported day in the create and update validators, not in the domain. Verify validator tests cover both days and their neighbors for each command.
- [x] 7.2 Reject null characters in the validators of every command that stores or queries free text, not in the domain. Verify validator tests, and that the API returns 400.
- [x] 7.3 Map `Entity` IDs as never generated. Verify against PostgreSQL that a movement and a member added to loaded aggregates are inserted, and that no model changes are pending.

## Verification record (2026-12-23)

- 6.1: build succeeded with 0 errors; 348 unit tests passed (126 domain, 222 application).
- 6.2 to 6.4: manual check, not part of the automated suite. 84 of 84 checks passed against a disposable PostgreSQL 18 database and two API instances. The concurrency checks ran 40 competing updates and 40 update/delete races, plus a membership removal and a deletion while an update waited for its lock, with no deadlock.
- 3.2 and 6.3: an independent review separately checked a transaction linked to a ledger only through goals. Missing rights returned 403, the update waited for that ledger's lock, and flips and deletion reached the goal movements.
- 7.1 to 7.3: after the follow-up fixes, 372 unit tests passed (143 domain, 229 application) and the extended manual check passed 99 of 99. A separate manual PostgreSQL check confirmed that a movement and a member added to loaded aggregates are inserted. EF reported no pending model changes. A null character in the login email returns 401, like every other login failure.
- 2.1 and 2.2: after replacing the encoded date cursor with the ID cursor, 348 unit tests passed (143 domain, 205 application; the encoded cursor's tests were removed with it) and the manual check passed 102 of 102, including deleted, unknown, and foreign cursors.
- 7.2: after moving the null-character rule from the domain to the validators, 347 unit tests passed (136 domain, 211 application) and the manual check passed 104 of 104.
- 7.1: after moving the date range rule from the domain to the validators, 349 unit tests passed (126 domain, 223 application) and the manual check passed 104 of 104.
- Post-verification refactoring (2026-12-24): permission service moved to the domain, query access checks changed to `ExistsForUserAsync`, the update validator's UTC rule removed, and tests reorganized around fixtures. The build succeeded and 338 unit tests passed. The manual PostgreSQL and HTTP checks above were not repeated.

## Workflow follow-up

- Archive the change after implementation and verification.
