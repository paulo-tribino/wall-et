using SharedKernel;

namespace Domain.Errors.Users;

public sealed class UserErrors
{
    public static readonly Error NotFound = new(
        "User.NotFound",
        "A user with the specified ID was not found.");

    public static readonly Error InactiveActor = new(
        "User.InactiveActor",
        "The authenticated account is no longer active.");

    public static readonly Error Forbidden = new(
        "User.Forbidden",
        "Users may only delete their own account.");

    public static readonly Error EmailAlreadyInUse = new(
        "User.EmailAlreadyInUse",
        "The provided email address is already in use.");

    public static readonly Error UsernameAlreadyInUse = new(
        "User.UsernameAlreadyInUse",
        "The provided username is already in use.");

    public static readonly Error InvalidCurrentPassword = new(
        "User.InvalidCurrentPassword",
        "The current password provided is incorrect.");
}
