# Design

## Context

Login creates a new family, and refresh hashes the presented token, resolves its family, and rotates under a PostgreSQL transaction-scoped advisory lock. The repository already revokes all unrevoked family members without filtering by expiry; the entity preserves existing revocation timestamps. JWTs contain user claims, not a family identifier, and are validated without consulting refresh-token state. See the proposal and capability spec for the intended behavior.

## Goals / Non-Goals

**Goals:**
- Reuse existing token hashing, family revocation, and transaction coordination.
- Make the logout/refresh ordering safe across concurrent requests and application instances.
- Ensure persistence failures cannot be reported as a successful logout.

**Non-Goals:**
- Immediately invalidate access tokens or log out other families.
- Add a new database schema, session registry, or access-token denylist.
- Change refresh-token expiry or rotation rules.

## Decisions

### Use the raw refresh token as the session credential

Add an anonymous `POST /api/auth/logout` request with a `refreshToken` field, matching the refresh endpoint's request shape. Validate that the token is not empty or whitespace; hash it using the existing provider and resolve the family from the stored hash. Do not require a valid access token or expose `familyId` as an authorization credential. A recognized token identifies its family whether active, expired, or revoked. Return 204 for recognized and unknown non-empty values; do not turn validation or persistence failures into success.

Alternatives: requiring a valid access token would prevent logout after its expiration, and accepting a bare family ID would allow anyone who knows that identifier to terminate the session.

### Serialize against refresh using the same family lock

After lookup, acquire the same `refresh-family:{familyId:N}` advisory transaction lock used by refresh. Share the lock-key construction between both flows to prevent accidental drift. Under the lock, revoke all unrevoked members using `RevokeFamilyAsync`, then commit the unit-of-work transaction before returning 204. No expiry check or call to `Rotate` is needed. If refresh commits first, logout sees and revokes its replacement; if logout commits first, refresh sees a revoked token and cannot rotate it. Unknown tokens do not acquire a family lock or modify data.

An unlocked update could race with insertion of a rotated replacement. A process-local lock would not coordinate multiple application instances.

### Correct missing-family lookup semantics

`GetFamilyIdByHashAsync` currently projects a non-nullable `Guid`, so `FirstOrDefaultAsync` returns `Guid.Empty` on a miss before conversion to `Guid?`. Project a nullable family ID or use an equivalent query that returns null when no row matches. Test both a real match and a miss; the existing refresh flow also relies on this contract.

### Test at appropriate boundaries

Use application tests for command behavior and validation, repository tests for hash lookup and revocation semantics, and HTTP-level tests for response and anonymous access. Exercise both concurrency orderings against PostgreSQL using independent contexts/connections: mocks or an in-memory provider cannot establish advisory-lock and transaction behavior. If integration-test infrastructure is absent, add the smallest appropriate test setup as part of this change.

## Risks / Trade-offs

- **An old token can terminate a live session** -> This is intentional for stale or expired clients; possession of any retained family token is sufficient to revoke that family, not to obtain new tokens.
- **An access token remains usable after logout** -> Its existing short lifetime limits the window; clients should discard their local tokens on logout.
- **Revocation is irreversible** -> Database rollback after deployment restores the old API behavior but cannot un-revoke sessions already ended.
- **Lock coordination can regress if keys differ** -> Centralize key construction and test both concurrency orderings on PostgreSQL.

## Migration Plan

Deploy the backend and expose the additive endpoint; no schema migration is expected. Clients can adopt it independently and discard their local credentials after invoking logout. Rolling back removes the endpoint but leaves completed revocations in place.
