# refresh-session-logout Specification

## Purpose

Allow clients to end a single refresh-token session by revoking its entire token family, even when the token held by the client has expired or been revoked.

## Requirements

### Requirement: Logout accepts a refresh token without an access token
The system SHALL expose `POST /api/auth/logout` with a JSON body containing a non-empty `refreshToken` and SHALL NOT require a valid access token to use it.

#### Scenario: Logout without bearer authentication
- **WHEN** a client sends a non-empty refresh token to the logout endpoint without an access token
- **THEN** the system processes logout using the supplied refresh token

#### Scenario: Missing or empty refresh token
- **WHEN** a logout request has a missing, null, empty, or whitespace-only refresh token
- **THEN** the system rejects the request as invalid and does not revoke a family

### Requirement: Recognized refresh tokens revoke their family
The system SHALL revoke every unrevoked refresh token in the family identified by a recognized supplied refresh token, regardless of expiry or revocation status of the supplied token or expiry of family members.

#### Scenario: Active token identifies its family
- **WHEN** logout is requested with an active recognized refresh token
- **THEN** all previously unrevoked tokens in its family are revoked, including expired family members
- **AND** tokens in other families remain unchanged

#### Scenario: Expired token identifies its family
- **WHEN** logout is requested with an expired recognized refresh token
- **THEN** all previously unrevoked tokens in its family are revoked

#### Scenario: Previously revoked token identifies its family
- **WHEN** logout is requested with an already-revoked recognized refresh token
- **THEN** all previously unrevoked tokens in its family are revoked
- **AND** existing revocation timestamps remain unchanged

### Requirement: Logout is idempotent and does not reveal token recognition
The system SHALL return HTTP 204 with no response body for a non-empty recognized or unrecognized refresh token after any applicable family revocation succeeds.

#### Scenario: Unknown token
- **WHEN** a client submits a non-empty refresh token that does not match a stored token
- **THEN** the system returns HTTP 204 without revoking any family

#### Scenario: Repeated logout
- **WHEN** a client submits the same recognized token after its family has already been revoked
- **THEN** the system returns HTTP 204 and preserves existing revocation timestamps

### Requirement: Logout and token rotation are coordinated
The system SHALL ensure that after a successful logout no refresh token in the identified family can be used to obtain new tokens, including when logout and refresh run concurrently.

#### Scenario: Refresh completes before concurrent logout
- **WHEN** refresh rotates a family token before a concurrent logout revokes that family
- **THEN** logout also revokes the replacement before returning success

#### Scenario: Logout completes before concurrent refresh
- **WHEN** logout revokes a family before a concurrent refresh rotates its token
- **THEN** the refresh cannot issue a replacement token

### Requirement: Logout does not immediately revoke access tokens
The system SHALL leave previously issued access tokens subject to their existing validation and expiration behavior after logout.

#### Scenario: Previously issued access token after logout
- **WHEN** a session is logged out while an access token it issued is still valid under existing validation rules
- **THEN** that access token remains usable until it is no longer valid under those rules
