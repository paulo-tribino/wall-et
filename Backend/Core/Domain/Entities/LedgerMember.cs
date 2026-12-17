using Domain.Enums;
using Domain.Errors;
using SharedKernel;

namespace Domain.Entities;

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

    public static Result<LedgerMember> Create(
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
}
