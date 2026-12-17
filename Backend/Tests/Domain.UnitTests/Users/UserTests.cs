using Domain.Entities.Users;

namespace Domain.UnitTests.Users;

public sealed class UserTests
{
    [Fact]
    public void Create_ReturnsUserWithAudit_WhenValuesAreProvided()
    {
        // Arrange
        var actorId = Guid.NewGuid();

        // Act
        var user = User.Create(
            "Name",
            "username",
            "user@example.com",
            "hash",
            actorId);

        // Assert
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("Name", user.Name);
        Assert.Equal("username", user.Username);
        Assert.Equal("user@example.com", user.Email);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal(actorId, user.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);
    }

    [Fact]
    public void UpdateProfile_UpdatesFieldsAndAudit_WhenCalled()
    {
        // Arrange
        var user = User.Create(
            "Name",
            "username",
            "user@example.com",
            "hash",
            null);

        var actorId = Guid.NewGuid();

        // Act
        user.UpdateProfile(
            "New Name",
            "newuser",
            "new@example.com",
            actorId);

        // Assert
        Assert.Equal("New Name", user.Name);
        Assert.Equal("newuser", user.Username);
        Assert.Equal("new@example.com", user.Email);
        Assert.Equal(actorId, user.UpdatedBy);
        Assert.Equal(DateTimeKind.Utc, user.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void UpdatePassword_UpdatesHashAndAudit_WhenCalled()
    {
        // Arrange
        var user = User.Create(
            "Name",
            "username",
            "user@example.com",
            "hash",
            null);

        var actorId = Guid.NewGuid();

        // Act
        user.UpdatePassword(
            "new-hash",
            actorId);

        // Assert
        Assert.Equal("new-hash", user.PasswordHash);
        Assert.Equal(actorId, user.UpdatedBy);
        Assert.Equal(DateTimeKind.Utc, user.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Delete_RecordsDeletionAudit_WhenCalled()
    {
        // Arrange
        var user = User.Create(
            "Name",
            "username",
            "user@example.com",
            "hash",
            null);

        var actorId = Guid.NewGuid();

        // Act
        user.Delete(actorId);

        // Assert
        Assert.Equal(actorId, user.DeletedBy);
        Assert.Equal(DateTimeKind.Utc, user.DeletedAt!.Value.Kind);
    }
}
