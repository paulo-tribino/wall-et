# Persistence conventions

- `ApplicationDbContext` implements `IApplicationDbContext`, exposes sets, and discovers `IEntityTypeConfiguration<T>` implementations from the persistence assembly. Follow existing `Configurations` and `TableNames` patterns when adding mappings.
- Put each entity configuration in its own file under a feature-specific `Configurations` folder. Match existing formatting: use descriptive lambda parameters and multiline fluent chains with separate blocks for mappings.
- Map PostgreSQL types, constraints, foreign keys, indexes, and delete behavior explicitly as required by the domain. Add and review an EF migration and snapshot for schema changes; preserve existing data and document destructive rollback behavior.
- Before adding a corrective migration, confirm whether the affected migration has run in a shared environment. If it has never run in one, replace and regenerate the unapplied migration from the current model instead of adding a corrective migration. If it has run in a shared environment, preserve migration history and create a forward migration. Do not roll back or modify a shared database to regenerate migrations.
- Implement application repository interfaces under `Repositories` for entity access and mutations; handlers explicitly save through `IUnitOfWork`. Implement read-view interfaces under `Views`, projecting only required DTO fields.
- Soft deletion is an audit marker, not a global query filter. Apply filtering deliberately according to each use case; do not silently add global filtering or cascading behavior.
- Register repositories/views in `Persistence/DI`. The context and unit of work share a scope; preserve this when working on transactions or advisory locks.
- EF metadata or an in-memory provider cannot verify PostgreSQL-specific migrations, constraints, or rollback. The repository currently has no persistence test project; report any verification that could not be performed.
