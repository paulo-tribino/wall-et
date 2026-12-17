# Presentation conventions

- Place one minimal API endpoint class per operation under `Endpoints/{Feature}`. Implement `IEndpoint.MapEndpoint`; endpoint classes are discovered by assembly scanning and mapped by WebApi.
- Use request records, including partial-class request files where appropriate, to bind HTTP input. Translate requests to application commands/queries and dispatch with `ISender.SendAsync`, passing the cancellation token.
- Keep domain and persistence logic out of endpoint handlers. Translate results to suitable HTTP responses and keep route, tags, summary, descriptions, and `Produces` metadata consistent with actual behavior.
- Choose authentication and authorization deliberately for each endpoint; do not treat an existing anonymous endpoint as a default policy. Never expose password hashes or secrets in responses or logs.
- Use existing presentation extensions and middleware for HTTP concerns; register cross-layer services in the appropriate layer and compose them in WebApi.
