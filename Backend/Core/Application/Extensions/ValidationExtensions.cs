using Application.Dtos.Base;
using Application.Errors;
using FluentValidation;

namespace Application.Extensions;

internal static class ValidationExtensions
{
    private const char NullCharacter = '\0';

    // PostgreSQL text cannot store a null character.
    public static IRuleBuilderOptions<T, string?> WithoutNullCharacter<T>(this IRuleBuilder<T, string?> rule)
    {
        return rule
            .Must(text => text is null || !text.Contains(NullCharacter))
            .WithMessage(ValidationErrors.NullCharacterNotAllowed.Description);
    }

    // PostgreSQL stores the limits of the DateTime range as infinity instead of a date.
    public static IRuleBuilderOptions<T, DateTime> StorableDate<T>(this IRuleBuilder<T, DateTime> rule)
    {
        return rule
            .Must(date =>
                date.Date > DateTime.MinValue.Date &&
                date.Date < DateTime.MaxValue.Date)
            .WithMessage(ValidationErrors.DateOutOfRange.Description);
    }

    public static IRuleBuilderOptions<T, int> ValidPageSize<T>(this IRuleBuilder<T, int> rule)
    {
        return rule
            .GreaterThan(0).WithMessage(ValidationErrors.PageSizeOutOfRange.Description)
            .LessThanOrEqualTo(CursorPaging.MaximumPageSize)
            .WithMessage(ValidationErrors.PageSizeTooLarge(CursorPaging.MaximumPageSize).Description);
    }
}
