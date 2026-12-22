namespace Presentation.Endpoints.Ledgers.Create;

internal sealed record CreateLedgerRequest(
    string Name,
    string? Description,
    string Currency);
