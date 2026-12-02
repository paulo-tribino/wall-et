using Application.Abstractions.Messaging;

namespace Application.UseCases.Authentication.Commands.Logout;

public sealed record LogoutCommand(string refreshToken) : ICommand;
