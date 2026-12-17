using Domain.Constants;
using Domain.Errors.Transactions;
using SharedKernel;

namespace Domain.Entities.Transactions;

public sealed class Transaction : Entity
{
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

    public static Result<Transaction> Create(
        string description,
        decimal amount,
        DateTime occurredAt,
        Guid? userId)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Length > FinancialFieldLengths.Description)
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidDescription);
        }

        if (amount <= 0)
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidAmount);
        }

        if (occurredAt.Kind != DateTimeKind.Utc)
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidTimestamp);
        }

        var transaction = new Transaction(
            Guid.CreateVersion7(),
            description,
            amount,
            occurredAt);

        transaction.SetCreated(userId);

        return Result.Success(transaction);
    }
}
