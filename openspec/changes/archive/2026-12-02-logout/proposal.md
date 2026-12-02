# Proposal

## Why

Clients currently have no logout endpoint to end a refresh-token session. They need a way to revoke that session even when the refresh token they hold has expired or was previously rotated.

## What Changes

- Add an anonymous logout endpoint that accepts a refresh token and revokes all tokens in its family, including expired tokens.
- Allow expired and already-revoked tokens to identify their family; preserve existing revocation timestamps and leave other families untouched.
- Return the same successful response for recognized and unrecognized non-empty tokens, making logout idempotent without revealing token existence.
- Coordinate logout with refresh rotation so a concurrent refresh cannot leave a usable token in the family after logout succeeds.
- Leave previously issued access tokens valid until their normal expiration.

## Capabilities

### New Capabilities

- `refresh-session-logout`: Ending an individual refresh-token session by revoking its token family.

### Modified Capabilities

None.

## Impact

- Backend authentication endpoint and application command handling, refresh-token repository lookup, and family transaction coordination.
- Authentication tests covering expiration, prior revocation, idempotency, family isolation, and concurrent rotation.
- No changes to JWT validation, other sessions, or the database schema are expected.
