using Domain.Entities.Users;

namespace Application.Abstractions.Authentication;

public interface IJwtProvider
{
    string Generate(User user);

    int ExpiresInSeconds { get; }
}
