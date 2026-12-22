using Domain.Constants;
using SharedKernel;

namespace Application.Errors;

public static class UserValidationErrors
{
    public static readonly Error UserIdRequired = new(
        "User.IdRequired",
        "User ID cannot be empty");

    public static readonly Error NameRequired = new(
        "User.NameRequired",
        "Name cannot be empty");

    public static readonly Error UsernameRequired = new(
        "User.UsernameRequired",
        "Username cannot be empty");

    public static readonly Error EmailRequired = new(
        "User.EmailRequired",
        "Email cannot be empty");

    public static readonly Error EmailInvalid = new(
        "User.EmailInvalid",
        "Invalid email address");

    public static readonly Error PasswordRequired = new(
        "User.PasswordRequired",
        "Password cannot be empty");

    public static readonly Error PasswordTooShort = new(
        "User.PasswordTooShort",
        $"Password must be at least {UserFieldLengths.MinimumPassword} characters");

    public static readonly Error CurrentPasswordRequired = new(
        "User.CurrentPasswordRequired",
        "Current password cannot be empty");

    public static readonly Error NewPasswordRequired = new(
        "User.NewPasswordRequired",
        "New password cannot be empty");

    public static readonly Error NewPasswordTooShort = new(
        "User.NewPasswordTooShort",
        $"New password must be at least {UserFieldLengths.MinimumPassword} characters");
}
