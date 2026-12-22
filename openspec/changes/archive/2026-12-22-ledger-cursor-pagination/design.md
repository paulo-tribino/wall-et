# Design

## Context

`LedgerView` materializes unordered, unbounded lists. `UserView` pages by offset through `Application/Dtos/Base/PagedList<T>`, which counts all rows and calls EF Core from the application layer. Both user GET endpoints call `AllowAnonymous`. IDs come from `Guid.CreateVersion7()`. See proposal.md for motivation.

## Goals / Non-Goals

**Goals:** one paging shape for every list; page in the database; keep EF Core queries in Persistence.

**Non-Goals:** snapshot-consistent traversal; authorization beyond "authenticated and active".

## Decisions

### A page result separate from the query
`CursorPage<T>(Items, PageSize, NextCursor)` in `Application/Dtos/Base`, with `Guid? NextCursor` and `HasNextPage` derived from it. It is a plain record with no EF Core. The `ToCursorPageAsync` extension in Persistence fetches `pageSize + 1` rows; `CursorPage<T>.Create` drops the extra one and takes the last returned ID. It replaces `PagedList<T>`.

### ID as order and cursor
Filter and order by `Id` before projecting to the DTO, then take rows with `Id > cursor`. Ordering and comparison run in PostgreSQL. A single immutable, unique key needs no tie-breaker, encoded cursor, or decoder.

Alternatives: name or creation time plus ID needs composite cursors and, for names, shifts on rename; offsets shift on insert and delete.

Version 7 IDs give approximately creation order. IDs created in the same millisecond may sort in either order, which does not affect correctness.

### Validation
An unparsable `cursor` fails query binding with 400. Any well-formed ID is accepted, including one from another list or a deleted item: it is only a position within rows the caller can already read. Page size uses shared defaults, limits, and the existing `ValidationErrors`.

In Development, minimal APIs throw `BadHttpRequestException` on a binding failure, so `ExceptionHandlerMiddleware` returns its status code instead of 500. This applies to binding failures on every endpoint.

### User read access
Both user GET endpoints require authorization. Their queries carry the actor ID from the token, and handlers check the actor is active, as ledger queries do. An inactive actor returns a distinct error mapped to 401, so that a missing target in `GET /api/users/{id}` keeps its current 400 response.

### No new index
The user list uses the primary key. Ledger and member lists are bounded by one user's memberships and one ledger.

## Concurrency and retries

Reads only: no locks, writes, or external effects, so repeating a request is safe. Access is checked on each request; an account deleted between the check and the query can still receive that one response, as with existing ledger reads. Pages are not a snapshot.

## Risks / Trade-offs

- [An item whose insert commits after a later ID was paged is missed] -> Reload from the first page.
- [Any registered user can read every account's email] -> Registration is open, so authentication only raises the bar; restrict visibility or fields in a separate change.
- [Old clients sending `page` silently get the first page] -> Update clients with the deployment.
- [Breaking responses and authentication] -> Deploy with updated clients; rollback needs them rolled back too. No data migration.
