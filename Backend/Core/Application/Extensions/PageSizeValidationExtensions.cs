using Application.Dtos.Base;
using Application.Errors;
using FluentValidation;

namespace Application.Extensions;

internal static class PageSizeValidationExtensions
{
    public static IRuleBuilderOptions<T, int> ValidPageSize<T>(this IRuleBuilder<T, int> rule)
    {
        return rule
            .GreaterThan(0).WithMessage(ValidationErrors.PageSizeOutOfRange.Description)
            .LessThanOrEqualTo(CursorPaging.MaximumPageSize)
            .WithMessage(ValidationErrors.PageSizeTooLarge(CursorPaging.MaximumPageSize).Description);
    }
}
