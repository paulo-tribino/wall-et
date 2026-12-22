namespace Presentation.Endpoints.Ledgers.Update;

internal sealed record UpdateLedgerRequest(
    string Name,
    string? Description,
    string Currency);
