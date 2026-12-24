using Domain.Constants;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using SharedKernel;

namespace Domain.Entities.Ledgers;

public sealed class Ledger : Entity
{
    private readonly List<LedgerMember> _members = [];

    private Ledger(
        Guid id,
        string name,
        string? description,
        string currency)
        : base(id)
    {
        Name = name;
        Description = description;
        Currency = currency;
    }

    private Ledger()
    {
    }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public string Currency { get; private set; }

    public IReadOnlyCollection<LedgerMember> Members => _members;

    private IEnumerable<LedgerMember> ActiveMembers => _members.Where(member => !member.DeletedAt.HasValue);

    public static Result<Ledger> Create(
        string name,
        string? description,
        string currency,
        Guid ownerId)
    {
        var validation = Validate(
            name,
            description,
            currency);

        if (validation.IsFailure)
        {
            return Result.Failure<Ledger>(validation.Error);
        }

        var ledger = new Ledger(
            Guid.CreateVersion7(),
            name,
            description,
            currency);

        ledger.SetCreated(ownerId);

        var owner = LedgerMember.Create(
            ledger.Id,
            ownerId,
            LedgerRole.Owner,
            ownerId);

        if (owner.IsFailure)
        {
            return Result.Failure<Ledger>(owner.Error);
        }

        ledger._members.Add(owner.Value!);

        return Result.Success(ledger);
    }

    public Result Update(
        string name,
        string? description,
        string currency,
        Guid actorId)
    {
        var permission = EnsureCanManage(actorId);
        if (permission.IsFailure)
        {
            return permission;
        }

        var validation = Validate(
            name,
            description,
            currency);

        if (validation.IsFailure)
        {
            return validation;
        }

        Name = name;
        Description = description;
        Currency = currency;

        SetUpdated(actorId);

        return Result.Success();
    }

    public Result Delete(Guid actorId)
    {
        var permission = EnsureCanManage(actorId);
        if (permission.IsFailure)
        {
            return permission;
        }

        SetDeleted(actorId);

        return Result.Success();
    }

    public Result ChangeMemberRole(
        Guid actorId,
        Guid memberId,
        LedgerRole newRole)
    {
        var permission = EnsureCanManage(actorId);
        if (permission.IsFailure)
        {
            return permission;
        }

        var member = FindActiveMember(memberId);
        if (member is null)
        {
            return Result.Failure(LedgerMemberErrors.NotFound);
        }

        if (member.Role == LedgerRole.Owner &&
            newRole == LedgerRole.Member &&
            IsLastActiveOwner(member))
        {
            return Result.Failure(LedgerMemberErrors.LastOwner);
        }

        return member.ChangeRole(newRole, actorId);
    }

    public Result RemoveMember(Guid actorId, Guid memberId)
    {
        var permission = EnsureCanManage(actorId);
        if (permission.IsFailure)
        {
            return permission;
        }

        var member = FindActiveMember(memberId);
        if (member is null)
        {
            return Result.Failure(LedgerMemberErrors.NotFound);
        }

        if (member.Role == LedgerRole.Owner && IsLastActiveOwner(member))
        {
            return Result.Failure(LedgerMemberErrors.LastOwner);
        }

        member.Delete(actorId);

        return Result.Success();
    }

    public Result RemoveMemberForAccountDeletion(Guid userId)
    {
        var departingMember = FindActiveMemberByUserId(userId);
        if (departingMember is null)
        {
            return Result.Failure(LedgerMemberErrors.NotFound);
        }

        if (!DeletedAt.HasValue)
        {
            var remainingMembers = ActiveMembers
                .Where(member => member.Id != departingMember.Id)
                .ToArray();

            if (!remainingMembers.Any(member => member.Role == LedgerRole.Owner))
            {
                var successor = remainingMembers
                    .Where(member => member.Role == LedgerRole.Member)
                    .OrderBy(member => member.CreatedAt)
                    .ThenBy(member => member.Id)
                    .FirstOrDefault();

                if (successor is null)
                {
                    SetDeleted(userId);
                }
                else
                {
                    var promotion = successor.ChangeRole(LedgerRole.Owner, userId);
                    if (promotion.IsFailure)
                    {
                        return promotion;
                    }
                }
            }
        }

        departingMember.Delete(userId);

        return Result.Success();
    }

    public Result EnsureCanRecord(Guid actorId)
    {
        var member = FindActiveMemberByUserId(actorId);
        if (DeletedAt.HasValue || member is null)
        {
            return Result.Failure(LedgerErrors.NotFound);
        }

        return Result.Success();
    }

    public Result EnsureCanChangeMovement(Guid actorId, Guid? movementCreatorId)
    {
        var member = FindActiveMemberByUserId(actorId);
        if (DeletedAt.HasValue || member is null)
        {
            return Result.Failure(LedgerErrors.NotFound);
        }

        if (member.Role != LedgerRole.Owner && movementCreatorId != actorId)
        {
            return Result.Failure(TransactionErrors.Forbidden);
        }

        return Result.Success();
    }

    internal Result<LedgerMember> AddMember(
        Guid userId,
        LedgerRole role,
        Guid actorId)
    {
        var permission = EnsureCanManage(actorId);
        if (permission.IsFailure)
        {
            return Result.Failure<LedgerMember>(permission.Error);
        }

        if (FindActiveMemberByUserId(userId) is not null)
        {
            return Result.Failure<LedgerMember>(LedgerMemberErrors.AlreadyMember);
        }

        var member = LedgerMember.Create(
            Id,
            userId,
            role,
            actorId);

        if (member.IsFailure)
        {
            return member;
        }

        _members.Add(member.Value!);

        return member;
    }

    private Result EnsureCanManage(Guid actorId)
    {
        var member = FindActiveMemberByUserId(actorId);
        if (DeletedAt.HasValue || member is null)
        {
            return Result.Failure(LedgerErrors.NotFound);
        }

        if (member.Role != LedgerRole.Owner)
        {
            return Result.Failure(LedgerErrors.Forbidden);
        }

        return Result.Success();
    }

    private bool IsLastActiveOwner(LedgerMember owner)
    {
        return !ActiveMembers.Any(member =>
            member.Id != owner.Id &&
            member.Role == LedgerRole.Owner);
    }

    private LedgerMember? FindActiveMemberByUserId(Guid userId)
    {
        return ActiveMembers.FirstOrDefault(member => member.UserId == userId);
    }

    private LedgerMember? FindActiveMember(Guid memberId)
    {
        return ActiveMembers.FirstOrDefault(member => member.Id == memberId);
    }

    private static Result Validate(string name, string? description, string currency)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > FinancialFieldLengths.Name)
        {
            return Result.Failure(LedgerErrors.InvalidName);
        }

        if (description?.Length > FinancialFieldLengths.Description)
        {
            return Result.Failure(LedgerErrors.InvalidDescription);
        }

        if (string.IsNullOrWhiteSpace(currency) ||
            currency.Length != FinancialFieldLengths.Currency ||
            currency.Any(character => character is < 'A' or > 'Z'))
        {
            return Result.Failure(LedgerErrors.InvalidCurrency);
        }

        return Result.Success();
    }
}
