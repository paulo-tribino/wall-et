using Domain.Constants;
using Domain.Errors.Ledgers;
using SharedKernel;

namespace Domain.Entities.Ledgers;

public sealed class Ledger : Entity
{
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

    public static Result<Ledger> Create(
        string name,
        string? description,
        string currency,
        Guid userId)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > FinancialFieldLengths.Name)
        {
            return Result.Failure<Ledger>(LedgerErrors.InvalidName);
        }

        if (description?.Length > FinancialFieldLengths.Description)
        {
            return Result.Failure<Ledger>(LedgerErrors.InvalidDescription);
        }

        if (string.IsNullOrWhiteSpace(currency) ||
            currency.Length != FinancialFieldLengths.Currency ||
            currency.Any(character => character is < 'A' or > 'Z'))
        {
            return Result.Failure<Ledger>(LedgerErrors.InvalidCurrency);
        }

        var ledger = new Ledger(
            Guid.CreateVersion7(),
            name,
            description,
            currency
        );

        ledger.SetCreated(userId);

        return Result.Success(ledger);
    }
}
