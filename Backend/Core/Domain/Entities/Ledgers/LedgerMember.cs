using Domain.Enums;
using Domain.Errors.Ledgers;
using SharedKernel;

namespace Domain.Entities.Ledgers;

public sealed class LedgerMember : Entity
{
    private LedgerMember(
        Guid id,
        Guid ledgerId,
        Guid userId,
        LedgerRole role)
        : base(id)
    {
        LedgerId = ledgerId;
        UserId = userId;
        Role = role;
    }

    private LedgerMember()
    {
    }

    public Guid LedgerId { get; private set; }

    public Guid UserId { get; private set; }

    public LedgerRole Role { get; private set; }

    internal static Result<LedgerMember> Create(
        Guid ledgerId,
        Guid userId,
        LedgerRole role,
        Guid? createdById)
    {
        if (!Enum.IsDefined(role))
        {
            return Result.Failure<LedgerMember>(LedgerMemberErrors.InvalidRole);
        }

        var member = new LedgerMember(
            Guid.CreateVersion7(),
            ledgerId,
            userId,
            role);

        member.SetCreated(createdById);

        return Result.Success(member);
    }

    internal Result ChangeRole(LedgerRole role, Guid? userId)
    {
        if (!Enum.IsDefined(role))
        {
            return Result.Failure(LedgerMemberErrors.InvalidRole);
        }

        Role = role;

        SetUpdated(userId);

        return Result.Success();
    }

    internal void Delete(Guid? userId)
    {
        SetDeleted(userId);
    }
}
