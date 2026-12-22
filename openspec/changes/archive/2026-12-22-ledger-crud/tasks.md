# Tasks

## 1. Domain behavior

- [x] 1.1 Add audited ledger update and soft-delete behavior with the existing name, description, and currency bounds; verify valid boundaries, invalid inputs, unchanged state on failure, and audit fields in domain tests.
- [x] 1.2 Add audited membership role-change and soft-delete behavior with role validation; verify valid and invalid roles, removal, and audit history in domain tests.
- [x] 1.3 Express Owner-preservation, membership role/removal eligibility, and account-deletion transition decisions in domain behavior or domain policies over supplied state; verify promotion, deterministic ties, last-Owner protection, and ledger deletion with domain tests independent of repositories and locks.

## 2. Persistence and coordination

- [x] 2.1 Add application ports and persistence implementations for active ledger and membership reads, caller-scoped projections, Owner counts, and deterministic promotion selection; verify exclusion of deleted users, memberships, and ledgers with persistence-focused tests.
- [x] 2.2 Replace the global ownership lock with transaction-scoped user and ledger locks, support ordered acquisition of multiple ledger locks, and preserve refresh-token lock behavior; verify commit, rollback, cancellation, lock-key isolation, deterministic ordering, and independent-resource progress against PostgreSQL.
- [x] 2.3 Review ledger and membership mappings, active uniqueness, restricted relationships, and whether a schema change is necessary; if needed, add and review an EF migration and rollback, and verify PostgreSQL constraints without deleting financial history.
- [x] 2.4 Review existing active username/email duplicates and comparison semantics, add appropriately filtered PostgreSQL uniqueness indexes and a reviewed migration/rollback, and translate constraint violations to existing errors; verify concurrent creation/profile conflicts, soft-deleted-account semantics, and unrelated registrations against PostgreSQL without altering existing user data.
- [x] 2.5 Coordinate profile and password updates with deletion using only the affected user lock, and remove ledger-wide locking from user registration; verify both deletion/update orderings, independent user updates and registrations, and unchanged refresh/logout behavior.

## 3. Ledger and membership use cases

- [x] 3.1 Coordinate validated ledger creation with the creator's user lock and atomically create the Owner membership; test successful creation, validation, deleted actors, creation versus deletion, and rollback on either write failing.
- [x] 3.2 Implement caller-scoped ledger list and detail queries and membership list queries; test Owner and Member access, nonmember concealment, deleted records, and absence of cross-ledger data.
- [x] 3.3 Coordinate Owner-only ledger updates and soft deletion using affected user and ledger locks; test Member/nonmember rejection, validation and auditing, retained financial data, unchanged amounts, and independent ledger progress.
- [x] 3.4 Coordinate Owner-only membership role updates and soft removal using affected user and ledger locks; test promotion, demotion, removal, last-Owner protection, self-removal, Member/nonmember rejection, audit history, and independent ledger progress.
- [x] 3.5 Refactor ledger and membership command handlers to orchestrate transactions, state loading, domain behavior, and persistence without embedding business decisions; verify domain-policy tests and existing authorization/result behavior.

## 4. Account deletion

- [x] 4.1 Coordinate account deletion with the departing user's lock and deterministically ordered affected ledger locks in one transaction, re-read protected state, and delegate transition decisions to domain behavior; test surviving Owners, deterministic promotion, sole-member ledger deletion, deleted-member exclusion, and unchanged financial history.
- [x] 4.2 Enforce an authenticated actor deleting only their own account at the endpoint (the command does not restrict the actor, so other callers must authorize it themselves); test anonymous, malformed identity, other-user, and successful self-deletion requests.
- [x] 4.3 Test account deletion across multiple ledgers and injected failures so no account, membership, or ledger change commits partially; retain existing refresh and logout behavior.

## 5. HTTP endpoints and documentation

- [x] 5.1 Add authenticated ledger create, list, get, update, and delete minimal endpoints using verified identity and existing sender/result patterns; verify HTTP authentication, Owner/Member permissions, nonmember/unknown 404 equivalence, request validation, and response metadata.
- [x] 5.2 Add authenticated membership list, role-change, and removal endpoints without an add-member or invitation endpoint; verify read access, Owner-only mutations, last-Owner conflict responses, and nonmember concealment.
- [x] 5.3 Document endpoint contracts and the breaking self-service deletion restriction in the project's API metadata or relevant documentation; verify currency changes are described as non-converting and ledger deletion as soft deletion.

## 6. Cross-cutting verification

- [x] 6.1 Exercise PostgreSQL-backed concurrent Owner removals, overlapping multi-ledger account deletions, membership changes during discovery, ledger creation versus deletion, and disjoint resource writes; verify ordered locking, independent progress, active Owners, and no partial state on failure.
- [x] 6.2 Run targeted domain and application tests, the full backend suite, and persistence/presentation integration projects; report results, retry limitations, and any unavailable PostgreSQL verification.
- [x] 6.3 Verify the deployment assumption that no ledgers exist before rollout, and document the need to stop or guard older writers during deployment and rollback.
- [x] 6.4 Review the target's active user duplicates and migration history before enabling uniqueness indexes, and document how to drain or guard old global-lock and direct writers during deployment and rollback; verify no destructive remediation or overlapping incompatible lock protocols are assumed.
