using Domain.Enums;

namespace Presentation.Endpoints.Ledgers.ChangeMemberRole;

internal sealed record ChangeLedgerMemberRoleRequest(LedgerRole? Role);
