using SharedKernel;

namespace Domain.Errors.Authentication;

public static class RefreshTokenErrors
{
    public static readonly Error Revoked = new(
        "RefreshToken.Revoked",
        "The refresh token has already been revoked.");

    public static readonly Error Expired = new(
        "RefreshToken.Expired",
        "The refresh token has expired.");

    public static readonly Error Invalid = new(
        "RefreshToken.Invalid",
        "Invalid refresh token.");
}
