using Domain.Entities.Authentication;
using Domain.Errors.Authentication;

namespace Domain.UnitTests.Authentication;

public sealed class RefreshTokenTests
{
    [Fact]
    public void CreateSession_ReturnsTokenWithNewFamily_WhenCalled()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;
        var expiresAt = createdAt.AddDays(1);

        // Act
        var token = RefreshToken.CreateSession(
            userId,
            "hash",
            createdAt,
            expiresAt);

        // Assert
        Assert.NotEqual(Guid.Empty, token.Id);
        Assert.NotEqual(Guid.Empty, token.FamilyId);

        Assert.Equal(userId, token.UserId);
        Assert.Equal("hash", token.TokenHash);

        Assert.Equal(createdAt, token.CreatedAt);
        Assert.Equal(expiresAt, token.ExpiresAt);

        Assert.False(token.IsRevoked);
    }

    [Fact]
    public void Rotate_RevokesOriginalAndPreservesFamily_WhenTokenIsActive()
    {
        // Arrange
        var createdAt = DateTime.UtcNow;
        var token = RefreshToken.CreateSession(
            Guid.NewGuid(),
            "hash",
            createdAt,
            createdAt.AddDays(1));

        var rotatedAt = createdAt.AddHours(1);

        // Act
        var result = token.Rotate(
            "new-hash",
            rotatedAt,
            rotatedAt.AddDays(1));

        // Assert
        Assert.True(result.IsSuccess);

        var replacement = Assert.IsType<RefreshToken>(result.Value);

        Assert.True(token.IsRevoked);
        Assert.Equal(rotatedAt, token.RevokedAt);
        Assert.Equal(token.FamilyId, replacement.FamilyId);
        Assert.Equal(token.UserId, replacement.UserId);
        Assert.Equal("new-hash", replacement.TokenHash);
        Assert.NotEqual(token.Id, replacement.Id);
    }

    [Fact]
    public void Rotate_ReturnsError_WhenTokenIsRevoked()
    {
        // Arrange
        var createdAt = DateTime.UtcNow;
        var token = RefreshToken.CreateSession(
            Guid.NewGuid(),
            "hash",
            createdAt,
            createdAt.AddDays(1));

        token.Revoke(createdAt);

        // Act
        var result = token.Rotate(
            "new-hash",
            createdAt,
            createdAt.AddDays(1));

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(RefreshTokenErrors.Revoked, result.Error);
    }

    [Fact]
    public void Rotate_ReturnsError_WhenTokenIsExpired()
    {
        // Arrange
        var createdAt = DateTime.UtcNow;
        var expiresAt = createdAt.AddDays(1);

        var token = RefreshToken.CreateSession(
            Guid.NewGuid(),
            "hash",
            createdAt,
            expiresAt);

        // Act
        var result = token.Rotate(
            "new-hash",
            expiresAt,
            expiresAt.AddDays(1));

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(RefreshTokenErrors.Expired, result.Error);
        Assert.False(token.IsRevoked);
    }

    [Fact]
    public void Revoke_RetainsOriginalTimestamp_WhenCalledTwice()
    {
        // Arrange
        var createdAt = DateTime.UtcNow;
        var token = RefreshToken.CreateSession(
            Guid.NewGuid(),
            "hash",
            createdAt,
            createdAt.AddDays(1));

        token.Revoke(createdAt);

        // Act
        token.Revoke(createdAt.AddHours(1));

        // Assert
        Assert.Equal(createdAt, token.RevokedAt);
    }
}
