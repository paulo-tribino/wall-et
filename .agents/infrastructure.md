# Infrastructure conventions

- Implement application-defined ports for technical services in `External/Infrastructure`; examples include `IPasswordHasher`, JWT, and refresh-token providers. Keep callers dependent on the abstraction.
- Register implementations and typed configuration through `Infrastructure/DI/DependencyInjection.cs` and compose the layer in WebApi.
- Preserve existing authentication, authorization, token rotation, password hashing, and secret-handling behavior unless a task explicitly changes it. Never log or commit passwords, tokens, or secrets.
- Follow established configuration and cancellation patterns where applicable, and test both successful and failure paths for security-sensitive changes.
- For external calls, jobs, or message delivery, consider duplicate execution across instances, retries, timeouts, cancellation, and failures after a side effect succeeds. Use provider-supported idempotency or durable deduplication where appropriate; do not rely on process-local state or assume a database transaction includes external effects. Use a durable outbox or equivalent when delivery must be coordinated with committed database changes, and report any remaining delivery or reconciliation limits.
