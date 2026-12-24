using Domain.Enums;
using Domain.Errors.Goals;
using Domain.Extensions;
using SharedKernel;

namespace Domain.Entities.Goals;

public sealed class GoalMovement : Entity
{
    private GoalMovement(
        Guid id,
        Guid goalId,
        Guid transactionId,
        Guid? categoryId,
        MovementType type)
        : base(id)
    {
        GoalId = goalId;
        TransactionId = transactionId;
        CategoryId = categoryId;
        Type = type;
    }

    private GoalMovement()
    {
    }

    public Guid GoalId { get; private set; }

    public Guid TransactionId { get; private set; }

    public Guid? CategoryId { get; private set; }

    public MovementType Type { get; private set; }

    public static Result<GoalMovement> Create(
        Guid goalId,
        Guid transactionId,
        Guid? categoryId,
        MovementType type,
        Guid? userId)
    {
        if (!Enum.IsDefined(type))
        {
            return Result.Failure<GoalMovement>(GoalMovementErrors.InvalidType);
        }

        var movement = new GoalMovement(
            Guid.CreateVersion7(),
            goalId,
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

    internal void Delete(Guid? userId)
    {
        SetDeleted(userId);
    }
}
