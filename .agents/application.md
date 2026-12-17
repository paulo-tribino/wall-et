# Application conventions

- Organize use cases under `UseCases/{Feature}/{Commands|Queries}/{Operation}/`. Use command/query records, internal sealed handlers, and operation-specific FluentValidation validators as appropriate.
- Implement `ICommand`, `ICommand<T>`, or `IQuery<T>` and the corresponding handler interface. `HandleAsync` returns `Result` or `Result<T>` and accepts a cancellation token; propagate it to async dependencies.
- Send requests through the project’s `ISender`, not MediatR. `AddApplication` discovers handlers and validators; `ValidationSenderDecorator` invokes the registered validator before dispatch and maps validation failures to application errors.
- Keep use-case orchestration in handlers. Depend on application abstractions, return named domain/application errors for expected failures, and use domain methods to change entities. Put input validation in a validator and domain invariants in the domain when applicable.
- Commands can use repository abstractions for entity changes, other service abstractions for technical operations, and `IUnitOfWork` to save. Queries can use view abstractions and DTO projections. Follow the feature’s existing semantics rather than assuming all operations return identical errors or have the same idempotency behavior.
- Define new ports under `Abstractions` and register their implementations in the relevant external layer. Consider concurrency and database constraints for uniqueness; application existence checks alone cannot prevent races.
