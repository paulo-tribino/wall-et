# Presentation conventions

- Place one minimal API endpoint class per operation under `Endpoints/{Feature}/{Operation}`. Implement `IEndpoint.MapEndpoint`; endpoint classes are discovered by assembly scanning and mapped by WebApi.
- Use request records, including partial-class request files where appropriate, to bind HTTP input. Translate requests to application commands/queries and dispatch with `ISender.SendAsync`, passing the cancellation token.
- Keep domain and persistence logic out of endpoint handlers. Translate results to suitable HTTP responses and keep route, tags, summary, descriptions, and `Produces` metadata consistent with actual behavior.
- Choose authentication and authorization deliberately for each endpoint; do not treat an existing anonymous endpoint as a default policy. Never expose password hashes or secrets in responses or logs.
- Use existing presentation extensions and middleware for HTTP concerns; register cross-layer services in the appropriate layer and compose them in WebApi.
- Define the contract for duplicate requests and concurrent changes, including appropriate conflict responses and retry behavior after a timeout or lost response. If an endpoint requires an idempotency key, define its scope, payload-mismatch and replay behavior, and ensure the underlying deduplication works across instances; an HTTP method or header alone does not provide that guarantee. Preserve security-sensitive replay behavior.
