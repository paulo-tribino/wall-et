# Tasks

## 1. Page type and ledger lists

- [x] 1.1 Add `CursorPage<T>` and named page-size default and limit; verify unit tests cover `HasNextPage` with and without a next cursor.
- [x] 1.2 Update the ledger and member queries, validators, handlers, and `ILedgerView`; verify tests cover page sizes 0, 1, 100, 101 and the existing not-found and inactive-actor cases.
- [x] 1.3 Implement the ID keyset queries in `LedgerView`; verify against PostgreSQL that traversal returns each item once in ID order, empty and exactly-full pages report no next page, deleted and foreign rows never appear, and the SQL uses `LIMIT`.
- [x] 1.4 Add `pageSize` and `cursor` to both ledger endpoints with updated metadata; verify over HTTP a two-page traversal and 400 responses.

## 2. User list and access

- [x] 2.1 Convert the user list query, validator, handler, `IUserView`, `UserView`, and endpoint to cursor pages; verify updated unit tests, and against PostgreSQL that traversal excludes deleted users.
- [x] 2.2 Require an active actor for both user reads; verify unit tests for active and deleted actors, and over HTTP that anonymous and deleted-actor requests get 401, a missing target still gets 400, and registration works anonymously.
- [x] 2.3 Delete `PagedList<T>` and `PageOutOfRange`; verify the solution builds and no references remain.

## 3. Documentation and integration

- [x] 3.1 Update `Backend/README.md` routes, access, and paging parameters, and add to `.agents/persistence.md` that views return lists only as cursor pages; verify the documented requests work.
- [x] 3.2 Run `dotnet build wall-et.sln` and `dotnet test wall-et.sln` from `Backend/`; record results.

## Results (2026-12-21)

- Build: 0 errors. Tests: all passed (180 after test files were later split per operation), after updating stale `ledger-crud` mocks and removing two tests for a handler-level self-deletion check that is enforced at the endpoint only.
- PostgreSQL 18 and HTTP checks passed against a disposable container. They were run by script; no integration tests were added.
