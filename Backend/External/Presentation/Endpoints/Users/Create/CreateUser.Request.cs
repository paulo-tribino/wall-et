namespace Presentation.Endpoints.Users.Create;

internal sealed record CreateUserRequest(
   string name,
   string username,
   string email,
   string password);
