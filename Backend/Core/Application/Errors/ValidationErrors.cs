// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using SharedKernel;

namespace Application.Errors
{
    public sealed class ValidationErrors
    {
        public static Error BadRequest(string description) => new("Validation.BadRequest", description);

        public static readonly Error ActorIdRequired = new(
            "Validation.ActorIdRequired",
            "Actor ID cannot be empty");

        public static readonly Error PageSizeOutOfRange = new(
            "Validation.PageSizeOutOfRange",
            "Page size must be greater than 0");

        public static Error PageSizeTooLarge(int maximum) => new(
            "Validation.PageSizeTooLarge",
            $"Page size must not exceed {maximum}");
    }
}
