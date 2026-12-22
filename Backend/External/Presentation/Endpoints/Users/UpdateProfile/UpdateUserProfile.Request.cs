namespace Presentation.Endpoints.Users.UpdateProfile;

internal sealed record UpdateUserProfileRequest(
    string name,
    string username,
    string email);
