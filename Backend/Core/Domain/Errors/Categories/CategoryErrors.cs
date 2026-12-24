using SharedKernel;

namespace Domain.Errors.Categories;

public static class CategoryErrors
{
    public static readonly Error InvalidName = new(
        "Category.InvalidName",
        "The category name exceeds the maximum length or is missing.");

    public static readonly Error NotAvailable = new(
        "Category.NotAvailable",
        "The category is not available in this ledger.");
}
