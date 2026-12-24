using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Extensions;
using SharedKernel;

namespace Domain.Entities.Ledgers;

public sealed class LedgerMovement : Entity
{
    private LedgerMovement(
        Guid id,
        Guid ledgerId,
        Guid transactionId,
        Guid? categoryId,
        MovementType type)
        : base(id)
    {
        LedgerId = ledgerId;
        TransactionId = transactionId;
        CategoryId = categoryId;
        Type = type;
    }

    private LedgerMovement()
    {
    }

    public Guid LedgerId { get; private set; }

    public Guid TransactionId { get; private set; }

    public Guid? CategoryId { get; private set; }

    public MovementType Type { get; private set; }

    public static Result<LedgerMovement> Create(
        Guid ledgerId,
        Guid transactionId,
        Guid? categoryId,
        MovementType type,
        Guid? userId)
    {
        if (!Enum.IsDefined(type))
        {
            return Result.Failure<LedgerMovement>(LedgerMovementErrors.InvalidType);
        }

        var movement = new LedgerMovement(
            Guid.CreateVersion7(),
            ledgerId,
            transactionId,
            categoryId,
            type);

        movement.SetCreated(userId);

        return Result.Success(movement);
    }

    internal void InvertType(Guid? userId)
    {
        Type = Type.Invert();

        SetUpdated(userId);
    }

    internal void ChangeCategory(Guid? categoryId, Guid? userId)
    {
        CategoryId = categoryId;

        SetUpdated(userId);
    }

    internal void Delete(Guid? userId)
    {
        SetDeleted(userId);
    }
}
