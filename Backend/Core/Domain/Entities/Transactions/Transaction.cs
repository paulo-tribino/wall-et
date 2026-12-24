using Domain.Constants;
using Domain.Entities.Goals;
using Domain.Entities.Ledgers;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using SharedKernel;

namespace Domain.Entities.Transactions;

public sealed class Transaction : Entity
{
    private static readonly decimal ExclusiveMaximumAmount =
        (decimal)Math.Pow(10, FinancialAmountLimits.Precision - FinancialAmountLimits.Scale);

    private readonly List<LedgerMovement> _ledgerMovements = [];
    private readonly List<GoalMovement> _goalMovements = [];

    private Transaction(
        Guid id,
        string description,
        decimal amount,
        DateTime occurredAt) :
        base(id)
    {
        Description = description;
        Amount = amount;
        OccurredAt = occurredAt;
    }

    private Transaction()
    {
    }

    public string Description { get; private set; }

    public decimal Amount { get; private set; }

    public DateTime OccurredAt { get; private set; }

    public IReadOnlyCollection<LedgerMovement> LedgerMovements => _ledgerMovements;

    public IReadOnlyCollection<GoalMovement> GoalMovements => _goalMovements;

    private IEnumerable<LedgerMovement> ActiveLedgerMovements =>
        _ledgerMovements.Where(movement => !movement.DeletedAt.HasValue);

    private IEnumerable<GoalMovement> ActiveGoalMovements =>
        _goalMovements.Where(movement => !movement.DeletedAt.HasValue);

    public static Result<Transaction> Create(
        string description,
        decimal amount,
        DateTime occurredAt,
        Guid? userId)
    {
        var validation = Validate(
            description,
            amount,
            occurredAt);

        if (validation.IsFailure)
        {
            return Result.Failure<Transaction>(validation.Error);
        }

        var transaction = new Transaction(
            Guid.CreateVersion7(),
            description,
            amount,
            occurredAt);

        transaction.SetCreated(userId);

        return Result.Success(transaction);
    }

    public Result<LedgerMovement> AddLedgerMovement(
        Guid ledgerId,
        Guid? categoryId,
        MovementType type,
        Guid? userId)
    {
        if (FindActiveLedgerMovement(ledgerId) is not null)
        {
            return Result.Failure<LedgerMovement>(LedgerMovementErrors.AlreadyExists);
        }

        var movement = LedgerMovement.Create(
            ledgerId,
            Id,
            categoryId,
            type,
            userId);

        if (movement.IsFailure)
        {
            return movement;
        }

        _ledgerMovements.Add(movement.Value!);

        return movement;
    }

    public LedgerMovement? FindActiveLedgerMovement(Guid ledgerId)
    {
        return ActiveLedgerMovements.FirstOrDefault(movement => movement.LedgerId == ledgerId);
    }

    public bool HasChanges(
        string description,
        decimal amount,
        DateTime occurredAt)
    {
        return Description != description ||
               Amount != amount ||
               OccurredAt != occurredAt ||
               OccurredAt.Kind != occurredAt.Kind;
    }

    public Result Update(
        string description,
        decimal amount,
        DateTime occurredAt,
        Guid? userId)
    {
        var validation = Validate(
            description,
            amount,
            occurredAt);

        if (validation.IsFailure)
        {
            return validation;
        }

        Description = description;
        Amount = amount;
        OccurredAt = occurredAt;

        SetUpdated(userId);

        return Result.Success();
    }

    public Result ChangeType(
        Guid ledgerId,
        MovementType type,
        Guid? userId)
    {
        if (!Enum.IsDefined(type))
        {
            return Result.Failure(LedgerMovementErrors.InvalidType);
        }

        var ledgerMovement = FindActiveLedgerMovement(ledgerId);
        if (ledgerMovement is null)
        {
            return Result.Failure(TransactionErrors.NotFound);
        }

        if (ledgerMovement.Type == type)
        {
            return Result.Success();
        }

        InvertMovementTypes(userId);

        return Result.Success();
    }

    public Result ChangeCategory(
        Guid ledgerId,
        Guid? categoryId,
        Guid? userId)
    {
        var movement = FindActiveLedgerMovement(ledgerId);
        if (movement is null)
        {
            return Result.Failure(TransactionErrors.NotFound);
        }

        movement.ChangeCategory(categoryId, userId);

        return Result.Success();
    }

    public void Delete(Guid? userId)
    {
        foreach (var movement in ActiveLedgerMovements)
        {
            movement.Delete(userId);
        }

        foreach (var movement in ActiveGoalMovements)
        {
            movement.Delete(userId);
        }

        SetDeleted(userId);
    }

    internal Result<GoalMovement> AddGoalMovement(
        Guid goalId,
        Guid? categoryId,
        MovementType type,
        Guid? userId)
    {
        var movement = GoalMovement.Create(
            goalId,
            Id,
            categoryId,
            type,
            userId);

        if (movement.IsFailure)
        {
            return movement;
        }

        _goalMovements.Add(movement.Value!);

        return movement;
    }

    private void InvertMovementTypes(Guid? userId)
    {
        foreach (var movement in ActiveLedgerMovements)
        {
            movement.InvertType(userId);
        }

        foreach (var movement in ActiveGoalMovements)
        {
            movement.InvertType(userId);
        }
    }

    private static Result Validate(
        string description,
        decimal amount,
        DateTime occurredAt)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Length > FinancialFieldLengths.Description)
        {
            return Result.Failure(TransactionErrors.InvalidDescription);
        }

        if (amount <= 0)
        {
            return Result.Failure(TransactionErrors.InvalidAmount);
        }

        if (!IsExactAmount(amount))
        {
            return Result.Failure(TransactionErrors.InexactAmount);
        }

        if (occurredAt.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(TransactionErrors.InvalidTimestamp);
        }

        return Result.Success();
    }

    private static bool IsExactAmount(decimal amount)
    {
        return amount < ExclusiveMaximumAmount &&
               decimal.Round(amount, FinancialAmountLimits.Scale) == amount;
    }
}
