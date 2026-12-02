# Tasks

## 1. Family lookup and coordination

- [x] 1.1 Correct `GetFamilyIdByHashAsync` to return null for an unknown hash; verify repository tests cover both a known family and a miss, and refresh still rejects unknown tokens.
- [x] 1.2 Share the existing family lock-key construction between refresh and logout without changing its value; verify tests assert the expected key and refresh behavior remains unchanged.
- [x] 1.3 Verify repository family revocation with tests covering expired and active members, preservation of existing revocation timestamps, and isolation of other families.

## 2. Logout command

- [x] 2.1 Add a logout command and non-empty refresh-token validation; verify null, empty, and whitespace input are rejected without repository mutations.
- [x] 2.2 Hash the supplied token, resolve its family regardless of token expiry or revocation, and revoke the family inside the shared locked transaction; verify command tests cover active, expired, already-revoked, and unknown tokens.
- [x] 2.3 Commit revocation before returning success and preserve existing timestamps on retries; verify tests cover repeat logout and transaction/persistence failure without false success.

## 3. HTTP endpoint

- [x] 3.1 Add and document `POST /api/auth/logout` in the authentication endpoint metadata, accepting JSON `refreshToken` without requiring an access token; verify HTTP tests for anonymous requests and invalid bodies.
- [x] 3.2 Return an empty HTTP 204 for recognized and unrecognized non-empty tokens, while surfacing validation and persistence failures appropriately; verify HTTP tests for success, unknown tokens, retries, and failures.
- [x] 3.3 Verify an existing valid access token remains usable after logout and a separate login family remains unaffected with HTTP-level tests.

## 4. Concurrent integration verification

- [x] 4.1 Add or reuse a PostgreSQL-backed test fixture with independent contexts/connections and verify the actual transaction-scoped advisory lock can coordinate requests.
- [x] 4.2 Verify refresh-first and logout-first interleavings against PostgreSQL: any replacement committed before logout is revoked, and a refresh after logout cannot issue a replacement.
- [x] 4.3 Run the relevant backend unit and integration test suites and verify they pass, including the existing refresh flow.
