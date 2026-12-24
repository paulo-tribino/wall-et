# Backend domain conventions

- Follow the patterns in `Backend/Core/Domain/Entities`: use sealed entities, private setters, a private constructor with explicit parameters, and a private parameterless constructor for EF Core.
- Expose static factory methods for creation. Generate GUID v7 IDs for entities with identity, pass values through the constructor, and explicitly set creation auditing.
- For expected domain validation failures, return `Result<T>` with specific `Error` values declared in `Domain.Errors`; don't use exceptions for these failures. Return the entity directly when creation cannot fail.
- When persistence bounds a domain field, validate the same bounds in every domain creation and update path before changing state. Keep limits shared between domain validation and EF mappings, and test the boundary and over-limit cases.
- Use `AuditableEntity` for audit fields and methods independently of identity; use `Entity` for audited entities with a GUID ID. Preserve audit history and existing key semantics when changing persistence models.
- Put domain behavior on entities: change state through methods instead of public setters. Pass the actor to state-changing methods and explicitly call `SetUpdated` or `SetDeleted` as appropriate.
- Auditing uses UTC and is explicit, not automatic: `SetCreated` and `SetDeleted` retain their first values; `SetUpdated` records the latest update. Actor IDs can be nullable when the operation has no actor.
- Put a rule that spans several aggregates in a domain service under `Domain/Services`, and domain extension methods under `Domain/Extensions`.
- Group domain errors by concept under `Domain/Errors`, with stable, descriptive error codes and messages. Keep plaintext password handling outside entities and sensitive hashes out of DTOs.
- `RefreshToken` has its own lifecycle and audit fields rather than inheriting `Entity`; follow its established behavior when changing authentication rather than forcing it into the general pattern.
- Keep tests and persistence mappings aligned with domain changes. PostgreSQL constraints require database verification; report when that verification is not performed.
