using Domain.Constants;
using Domain.Errors.Goals;
using SharedKernel;

namespace Domain.Entities.Goals;

public sealed class Goal : Entity
{
    private Goal(
        Guid id,
        Guid ledgerId,
        string name,
        string? description,
        decimal targetAmount,
        DateOnly? targetDate)
        : base(id)
    {
        LedgerId = ledgerId;
        Name = name;
        Description = description;
        TargetAmount = targetAmount;
        TargetDate = targetDate;
    }

    private Goal()
    {
    }

    public Guid LedgerId { get; private set; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public decimal TargetAmount { get; private set; }

    public DateOnly? TargetDate { get; private set; }

    public static Result<Goal> Create(
        Guid ledgerId,
        string name,
        string? description,
        decimal targetAmount,
        DateOnly? targetDate,
        Guid? userId)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > FinancialFieldLengths.Name)
        {
            return Result.Failure<Goal>(GoalErrors.InvalidName);
        }

        if (description?.Length > FinancialFieldLengths.Description)
        {
            return Result.Failure<Goal>(GoalErrors.InvalidDescription);
        }

        if (targetAmount <= 0)
        {
            return Result.Failure<Goal>(GoalErrors.InvalidTargetAmount);
        }

        var goal = new Goal(
            Guid.CreateVersion7(),
            ledgerId,
            name,
            description,
            targetAmount,
            targetDate);

        goal.SetCreated(userId);

        return Result.Success(goal);
    }
}
