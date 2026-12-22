using Domain.Entities.Ledgers;
using Domain.Enums;
using Domain.Errors.Ledgers;

namespace Domain.UnitTests.Ledgers;

public sealed class LedgerMemberTests
{
    [Theory]
    [InlineData(LedgerRole.Owner)]
    [InlineData(LedgerRole.Member)]
    public void ChangeRole_UpdatesRoleAndAudit_WhenRoleIsValid(LedgerRole role)
    {
        // Arrange
        var creatorId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var member = LedgerMember.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            LedgerRole.Member,
            creatorId).Value!;

        // Act
        var result = member.ChangeRole(role, actorId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(role, member.Role);
        Assert.Equal(creatorId, member.CreatedBy);
        Assert.Equal(actorId, member.UpdatedBy);
        Assert.Equal(DateTimeKind.Utc, member.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void ChangeRole_LeavesStateUnchanged_WhenRoleIsInvalid()
    {
        // Arrange
        var member = LedgerMember.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            LedgerRole.Owner,
            Guid.NewGuid()).Value!;

        // Act
        var result = member.ChangeRole((LedgerRole)99, Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMemberErrors.InvalidRole, result.Error);
        Assert.Equal(LedgerRole.Owner, member.Role);
        Assert.Null(member.UpdatedAt);
        Assert.Null(member.UpdatedBy);
    }

    [Fact]
    public void Delete_PreservesAuditHistory_WhenCalledRepeatedly()
    {
        // Arrange
        var creatorId = Guid.NewGuid();
        var updaterId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var member = LedgerMember.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            LedgerRole.Member,
            creatorId).Value!;

        member.ChangeRole(LedgerRole.Owner, updaterId);

        var updatedAt = member.UpdatedAt;

        // Act
        member.Delete(actorId);
        var deletedAt = member.DeletedAt;
        member.Delete(Guid.NewGuid());

        // Assert
        Assert.Equal(creatorId, member.CreatedBy);
        Assert.Equal(updaterId, member.UpdatedBy);
        Assert.Equal(updatedAt, member.UpdatedAt);
        Assert.Equal(actorId, member.DeletedBy);
        Assert.Equal(deletedAt, member.DeletedAt);
        Assert.Equal(DateTimeKind.Utc, member.DeletedAt!.Value.Kind);
    }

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
