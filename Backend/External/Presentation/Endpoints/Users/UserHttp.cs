using Domain.Errors.Users;
using Microsoft.AspNetCore.Http;
using SharedKernel;

namespace Presentation.Endpoints.Users;

internal static class UserHttp
{
    public const string BaseRoute = "/api/users";
    public const string ByIdRoute = BaseRoute + "/{id:guid}";
    public const string MeRoute = BaseRoute + "/me";
    public const string MeProfileRoute = MeRoute + "/profile";
    public const string MePasswordRoute = MeRoute + "/password";

    public static IResult Error(Error error)
    {
        if (error == UserErrors.NotFound ||
            error == UserErrors.InactiveActor)
        {
            return Results.Unauthorized();
        }

        return Results.BadRequest(error);
    }
}
