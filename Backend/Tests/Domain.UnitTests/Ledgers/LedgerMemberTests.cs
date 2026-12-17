using Domain.Entities.Ledgers;
using Domain.Enums;
using Domain.Errors.Ledgers;

namespace Domain.UnitTests.Ledgers;

public sealed class LedgerMemberTests
{
    [Theory]
    [InlineData(LedgerRole.Owner)]
    [InlineData(LedgerRole.Member)]
    public void Create_ReturnsMember_WhenRoleIsValid(LedgerRole role)
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        // Act
        var result = LedgerMember.Create(
            ledgerId,
            userId,
            role,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        var member = Assert.IsType<LedgerMember>(result.Value);

        Assert.NotEqual(Guid.Empty, member.Id);
        Assert.Equal(ledgerId, member.LedgerId);
        Assert.Equal(userId, member.UserId);
        Assert.Equal(role, member.Role);
        Assert.Equal(actorId, member.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, member.CreatedAt.Kind);
    }

    [Fact]
    public void Create_ReturnsError_WhenRoleIsInvalid()
    {
        // Arrange
        var role = (LedgerRole)99;

        // Act
        var result = LedgerMember.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            role,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMemberErrors.InvalidRole, result.Error);
    }
}
