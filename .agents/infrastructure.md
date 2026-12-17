# Infrastructure conventions

- Implement application-defined ports for technical services in `External/Infrastructure`; examples include `IPasswordHasher`, JWT, and refresh-token providers. Keep callers dependent on the abstraction.
- Register implementations and typed configuration through `Infrastructure/DI/DependencyInjection.cs` and compose the layer in WebApi.
- Preserve existing authentication, authorization, token rotation, password hashing, and secret-handling behavior unless a task explicitly changes it. Never log or commit passwords, tokens, or secrets.
- Follow established configuration and cancellation patterns where applicable, and test both successful and failure paths for security-sensitive changes.
