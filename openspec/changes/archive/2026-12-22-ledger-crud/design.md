# Design

## Context

`Ledger` and `LedgerMember` are separate audited entities. The current implementation has ledger and membership use cases and endpoints, creates the initial Owner in an application transaction, and coordinates account deletion with memberships. Memberships have an active-only uniqueness index, and deleted records are not globally filtered. JWT validation does not itself check whether the account has since been deleted; application use cases must recheck active identity.

Financial records reference ledgers, sometimes through shared transactions, and physical foreign-key deletions are restricted. The current implementation uses one transaction-scoped advisory lock for all ledger and user writes; it must be replaced with resource-scoped coordination. The existing unit of work accepts one lock key and must support acquiring the required scoped locks in a single transaction without changing refresh-token family locking. See the proposal and delta specs for behavior and motivation.

## Goals / Non-Goals

**Goals:**
- Preserve ownership and authorization across ledger operations, account deletion, and concurrent requests.
- Fit the existing application ports, domain behavior, persistence, minimal endpoints, and explicit audit model.
- Retain shared financial data without introducing new cascade behavior.

**Non-Goals:**
- Introduce invitations, add-member APIs, currency conversion, or a general account authorization overhaul.
- Change the existing logout contract or revoke all issued access tokens globally.
- Backfill preexisting ledgers; the agreed deployment assumption is that none exist.

## Decisions

### Identity and access at use-case boundaries

Require bearer authentication on ledger and membership endpoints and the existing user deletion endpoint. Resolve the actor from the verified subject claim, reject missing or malformed identity, and verify an active user in the application flow. Require the deletion target to equal the actor. Do not trust actor or role values supplied by the client. A previously issued token for a deleted account must not enable new ledger work, even though token cryptographic validation can still succeed.

Use explicit active-user, active-ledger, and active-membership predicates in views and repositories. Scope ledger lists and reads to the caller; for ID-based operations, return the same not-found result for missing and nonmember ledgers. Once membership is established, reject Member mutations as forbidden and last-Owner changes as a conflict. Only project membership data to active members. Apply the same checks to every membership route. This is preferred to relying only on endpoint policies or unfiltered repository lookups, which can miss resource-specific access rules.

### Domain and persistence boundaries

Add audited domain behavior for ledger updates and soft deletion, and membership role changes and removal, reusing existing field limits and role validation. Orchestrate ledger creation and Owner membership creation in one application transaction; reject any failure without committing either. Expose purpose-specific repositories/views for active records, member roles, Owner counts, and deterministic promotion selection. Maintain existing active membership uniqueness and restricted foreign keys. Do not infer conversion from a currency update or rewrite shared transactions.

Soft-delete the ledger itself and exclude its children through the ledger's active state; keep financial records and their audit history untouched. On account deletion, soft-delete the departing user's memberships for audit consistency, and select eligible members by membership creation timestamp then membership ID. Do not hard-delete or cascade financial data: a transaction may also belong to a different ledger.

Keep command handlers limited to use-case orchestration: acquire the required transaction and locks, load and revalidate state through ports, invoke domain behavior, persist, and translate results. Put Owner-preservation, membership role/removal eligibility, and account-deletion transition decisions in domain entities or domain policies over explicitly supplied state. Domain policies do not access repositories, HTTP, EF, or technical locks. Do not merely move business decision branches into another application orchestrator; the domain rules must be independently testable.

`Ledger` is the aggregate root for these rules and owns its `Members`. `Ledger.Create` adds the creator as Owner, and Owner-only management, member role changes, member removal, last-Owner protection, and account-deletion succession are methods on the aggregate. Membership creation and mutation stay internal to the domain, so memberships change only through the aggregate. After acquiring the locks, repositories load the ledger with its active members (not soft-deleted, and belonging to an active user). Account deletion also loads soft-deleted ledgers so that only the departing membership ends. Handlers do not supply Owner counts or remaining members.

### Coordinate only affected resources

Use distinct, stable PostgreSQL transaction-scoped locks keyed by user ID and ledger ID. Never acquire a single lock shared by every ledger. An ownership-sensitive ledger mutation acquires the acting user's lock and the affected ledger's lock before re-reading the active actor, ledger, membership, target, and Owner state. Ledger creation acquires the creator's user lock before re-reading the actor and atomically creating the ledger and initial Owner membership. Profile and password updates acquire only the affected user's lock before re-reading and changing that user. Registration does not acquire a ledger lock or a lock shared by unrelated users.

Account deletion acquires the departing user's lock, discovers their unended memberships, then acquires all affected ledger locks in a deterministic ledger-ID order within the same transaction. Re-read the user, memberships, ledgers, eligible users, and Owner state after acquiring the relevant locks; compute domain transitions and commit them atomically. All writers acquire user locks before ledger locks and ledger locks in the same order. No existing public operation adds membership to an existing ledger: membership discovery can therefore shrink while locks are acquired but cannot gain an existing-ledger membership. Re-read after locking and ignore memberships that have ended. Any future add-member or invitation writer must coordinate with the affected user's lock, or redesign and prove stable discovery, before it is enabled. Every competing writer must participate; older application versions and direct database writes can bypass the protocol.

Profile and password updates change the tracked user, and the unit of work saves only the changed fields on commit. Protecting the user across the read and write still prevents a stale read from acting on a deleted account or overwriting another protected update. If deletion commits first, the update returns user-not-found; if an update commits first, deletion re-reads the updated user. The critical section should exclude expensive hashing where safely possible, while password verification and the active account state are rechecked under user protection. These operations have no external side effects.

### Enforce user uniqueness without global locks

Enforce active username and email uniqueness with separate PostgreSQL unique constraints or unique indexes filtered to active accounts, preserving the existing comparison and soft-deletion semantics. Registration and profile updates may retain prechecks for friendly validation, but database constraints decide concurrent races; translate the specific constraint conflicts into the existing username/email-in-use results. Hash registration passwords outside any ledger critical section. Review existing duplicates, comparison/collation behavior, migration history, and rollback implications before creating the migration; do not silently delete or alter existing users. If a target has incompatible data, stop and agree a separate remediation.

### Retry and cancellation behavior

Ledger creation has no operation identity or idempotency key. A repeat after a lost response may create a second ledger, so clients must not blindly retry an unknown outcome. Listing ledgers can help investigation but cannot prove which request created a ledger because names and payloads are not unique. Repeating a successful ledger or membership removal returns not-found; repeating an update or role assignment may update audit fields again. A repeated self-deletion is rejected once the account is inactive. Failure or cancellation before commit rolls back; a lost response or connection failure during commit can leave an unknown outcome and must not be assumed to have rolled back.

## Risks / Trade-offs

- [Deadlocks or missed memberships] -> Acquire user locks before ledger locks, sort all ledger IDs, re-read protected state, and require future membership-add writers to coordinate with the affected user.
- [Resource contention] -> Keep user and ledger critical sections short; unrelated resources must not share an application-level ownership lock.
- [Old deployments or direct writes bypass the protocol] -> Deploy without overlapping old writers and restrict direct modifications to these records. The invariant is enforced by coordinated application writes, not by an existing database constraint.
- [Expired authorization races] -> Re-read identity, membership, and role after acquiring the lock for mutations; never rely solely on token claims or an earlier read.
- [Changed currency can reinterpret historical amounts and shared transactions] -> Document that updates never convert amounts; tests retain the numeric values and related records.
- [Soft-deleted ledger data remains stored] -> Every future feature accessing ledger-owned data must explicitly filter and authorize against the active ledger and caller's membership.
- [Loading every active member per membership command] -> Membership commands load the full set of active members into the `Ledger` aggregate. This is acceptable for expected ledger sizes. If ledgers grow very large, revisit it: for example, load only the actor, the target member, and an Owner count into the aggregate, or move the last-Owner check to a database-side count under the existing ledger lock.
- [Existing user endpoints have broader authentication weaknesses] -> Secure deletion here because it affects the ledger invariant; other endpoints remain outside this change and should be assessed separately.

## Migration Plan

1. Verify the agreed assumption that there are no existing ledgers before enabling the new invariant. If any exist, stop rollout and determine a separate remediation rather than silently assigning or deleting data.
2. Before applying user uniqueness indexes, check existing active usernames and emails for duplicates using the intended database comparison semantics. If incompatible data exists, stop and agree a separate remediation; review the migration and rollback, and establish whether existing migrations ran in a shared environment before changing migration history.
3. Deploy the new code and schema changes together, draining or guarding older user and ledger writers so all affected operations follow the scoped protocol. Do not run old global-lock writers concurrently with scoped writers: their lock keys do not coordinate.
4. Roll back application code only with user and ledger writes stopped or with an equivalent coordination guard in place; old code can create ownerless ledgers, overwrite user deletion, or delete users without reassignment. Preserve all soft-deleted financial records during rollback.
