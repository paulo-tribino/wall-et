namespace Presentation.Endpoints.Users.UpdatePassword;

internal sealed record UpdateUserPasswordRequest(
    string currentPassword,
    string newPassword);
