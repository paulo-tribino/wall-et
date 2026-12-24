# Code style, naming, and responsibilities

Applies to all C# in `Backend`, including tests. `Backend/.editorconfig` covers spacing and braces; this guide covers what it does not.

## Line breaks

- Three or more parameters or arguments: break after `(`, one per line, with `)` kept on the last line. This applies to declarations, constructors, records, factory calls, and method calls.
- One or two stay on one line. Break them one per line when the line would exceed 120 characters.
- When breaking a base list or constraint, indent it on the next line (`: base(id)`, `: ICommand<T>`).
- Fluent chains: one call per line, indented once, including endpoint metadata, LINQ, and DI registration.
- Multi-condition `if`: one condition per line, with the operator at the end of the line.

```csharp
var ledger = new Ledger(
    Guid.CreateVersion7(),
    name,
    description,
    currency);
```

## Blank lines and control flow

- Separate logical steps with one blank line: load, check, change, commit, return.
- After a single-line lookup or check, put its guard directly underneath (`var ledger = ...;` then `if (ledger is null)`).
- After a statement that spans several lines, leave a blank line before its guard.
- In endpoints, leave a blank line between `SendAsync` and `if (result.IsFailure)`.
- Leave a blank line before the final `return`.
- Use guard clauses with early returns instead of `else` chains. Always use braces.
- Do not use ternaries; use early returns.

## Naming

- Injected fields are `private readonly`, named `_` plus the interface name without `I`, in camelCase: `IUserRepository _userRepository`, `IUnitOfWork _unitOfWork`, `IRefreshTokenProvider _refreshTokenProvider`. The constructor parameter has the same name without `_`.
- Exception: `IApplicationDbContext _context`.
- Declare fields, constructor parameters, and assignments in the same order. In command handlers, list repositories first, then services, then `IUnitOfWork` last.
- Use explicit constructors with `private readonly` fields. Do not use primary constructors in handlers, repositories, views, or services (middleware is the existing exception).
- Handler parameters are named `command` or `query`. Lambdas name the thing they hold (`ledger => ledger.Id`), not `x`.
- Files and types: `{Operation}Command.cs`, `{Operation}Command.Validator.cs`, `{Operation}CommandHandler.cs` (same for queries); `{Operation}.cs` and `{Operation}.Request.cs` for endpoints.
- The endpoint's private handler is `HandleAsync`, and its `HttpContext` parameter is `context`. Some user endpoints use older names.
- Positional record properties use PascalCase (`ActorId`). Some older records use camelCase; do not copy it, and do not rename it as part of unrelated work.
- Name repository methods so they explain themselves; do not add XML summaries to repository interfaces.
- Async methods end in `Async` and take `CancellationToken cancellationToken` last, unless a `params` argument must follow it.
- Types are `internal sealed` unless another assembly needs them.

## Member order

Constants and static fields, instance fields, constructors, properties, public methods, internal methods, private methods.

## Responsibilities

| Piece | Does | Does not |
| --- | --- | --- |
| Endpoint | Bind the request, build the command or query, send it, map the `Result` to HTTP | Hold business rules or access data |
| Validator | Check the shape of input | Check state in the database |
| Command handler | Lock, check the actor, load, call domain behavior, commit | Re-implement domain rules |
| Query handler | Authorize and delegate to a view | Change state |
| Entity | Enforce invariants and permissions, return `Result` | Know about persistence or HTTP |
| Repository | Load and add aggregates, one query per method | Save changes |

## Feature patterns

- Endpoint parameters: route IDs, request, `HttpContext`, `ISender`, `CancellationToken`, then `[FromQuery]` values. Get the actor with `context.GetRequiredUserId()`.
- Keep a feature's route constants and error-to-HTTP mapping in `{Feature}Http`.
- Locking commands: begin the locked transaction, check the actor, load, call the domain method, `CommitAsync`. Without a lock, save through `IUnitOfWork.SaveChangesAsync`.
- Lock keys come from a static `{Concept}Lock.GetKey` in `Application/Locks`.
- Views compose private `IQueryable` helpers (`ActiveLedgers`, `ToLedgerDtos`). Use query syntax for joins, with each clause keyword on its own line.
- Share a repeated validation rule through a rule-builder extension in `Application/Extensions/ValidationExtensions.cs` (`ValidPageSize`).
- Map expected database constraint violations in an `IConstraintErrorMapper`, using named index constants, not in handlers.

## Code quality

- A method does one thing. Split multi-step work into small private methods named for the step (`BuildClaims`, `BuildSigningCredentials`, `TryGetUserId`).
- Extract a rule used twice into a named private method (`EnsureCanManage`, `IsLastActiveOwner`).
- In DI classes, use one private `Add{Concern}` extension per concern, each returning `IServiceCollection`.
- Do not catch `Exception` in handlers or return exception messages to clients; the exception middleware handles unexpected failures.
