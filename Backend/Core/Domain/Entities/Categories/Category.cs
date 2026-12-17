using Domain.Constants;
using Domain.Errors.Categories;
using SharedKernel;

namespace Domain.Entities.Categories;

public sealed class Category : Entity
{
    private Category(
        Guid id,
        string name,
        Guid? ledgerId)
        : base(id)
    {
        Name = name;
        LedgerId = ledgerId;
    }

    private Category()
    {
    }

    public string Name { get; private set; }

    public Guid? LedgerId { get; private set; }

    public static Result<Category> Create(
        string name,
        Guid? ledgerId,
        Guid? userId)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > FinancialFieldLengths.Name)
        {
            return Result.Failure<Category>(CategoryErrors.InvalidName);
        }

        var category = new Category(
            Guid.CreateVersion7(),
            name,
            ledgerId);

        category.SetCreated(userId);

        return Result.Success(category);
    }
}
