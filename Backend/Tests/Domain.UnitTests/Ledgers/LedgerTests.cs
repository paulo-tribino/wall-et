using Domain.Constants;
using Domain.Entities.Ledgers;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using SharedKernel;

namespace Domain.UnitTests.Ledgers;

public sealed class LedgerTests
{
    [Fact]
    public void Update_ChangesValuesAndAudit_WhenValuesAreValid()
    {
        // Arrange
        var creatorId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(creatorId, "Original");

        ledger.AddMember(
            actorId,
            LedgerRole.Owner,
            creatorId);

        var name = new string('n', FinancialFieldLengths.Name);
        var description = new string('d', FinancialFieldLengths.Description);

        // Act
        var result = ledger.Update(
            name,
            description,
            "USD",
            actorId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(name, ledger.Name);
        Assert.Equal(description, ledger.Description);
        Assert.Equal("USD", ledger.Currency);
        Assert.Equal(creatorId, ledger.CreatedBy);
        Assert.Equal(actorId, ledger.UpdatedBy);
        Assert.Equal(DateTimeKind.Utc, ledger.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Update_AcceptsNullDescription_WhenValuesAreValid()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId, "Original", "Description");

        // Act
        var result = ledger.Update(
            "L",
            null,
            "USD",
            ownerId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(ledger.Description);
    }

    [Theory]
    [InlineData(null, "Description", "USD")]
    [InlineData(" ", "Description", "USD")]
    [InlineData("New", "Description", "eur")]
    [InlineData("New", "Description", "EU")]
    [InlineData("New", "Description", " ")]
    public void Update_LeavesStateUnchanged_WhenValuesAreInvalid(
        string? name,
        string? description,
        string currency)
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId, "Original", "Original description");

        // Act
        var result = ledger.Update(
            name!,
            description,
            currency,
            ownerId);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Original", ledger.Name);
        Assert.Equal("Original description", ledger.Description);
        Assert.Equal("EUR", ledger.Currency);
        Assert.Null(ledger.UpdatedAt);
        Assert.Null(ledger.UpdatedBy);
    }

    [Fact]
    public void Update_LeavesStateUnchanged_WhenFieldsExceedBounds()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId, "Original");

        // Act
        var invalidName = ledger.Update(
            new string('n', FinancialFieldLengths.Name + 1),
            null,
            "USD",
            ownerId);

        var invalidDescription =
            ledger.Update(
                "New",
                new string('d', FinancialFieldLengths.Description + 1),
                "USD",
                ownerId);

        // Assert
        Assert.True(invalidName.IsFailure);
        Assert.Equal(LedgerErrors.InvalidName, invalidName.Error);
        Assert.True(invalidDescription.IsFailure);
        Assert.Equal(LedgerErrors.InvalidDescription, invalidDescription.Error);
        Assert.Equal("Original", ledger.Name);
        Assert.Null(ledger.Description);
        Assert.Equal("EUR", ledger.Currency);
        Assert.Null(ledger.UpdatedAt);
    }

    [Fact]
    public void Delete_PreservesFirstDeletionAudit_WhenCalledRepeatedly()
    {
        // Arrange
        var creatorId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(creatorId);

        ledger.AddMember(
            actorId,
            LedgerRole.Owner,
            creatorId);

        // Act
        var deletion = ledger.Delete(actorId);
        var deletedAt = ledger.DeletedAt;
        var repeated = ledger.Delete(creatorId);

        // Assert
        Assert.True(deletion.IsSuccess);
        Assert.True(repeated.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, repeated.Error);
        Assert.Equal(actorId, ledger.DeletedBy);
        Assert.Equal(deletedAt, ledger.DeletedAt);
        Assert.Equal(DateTimeKind.Utc, ledger.DeletedAt!.Value.Kind);
        Assert.Equal(creatorId, ledger.CreatedBy);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Management_RejectsMemberAndNonmember_WithoutChanges(bool isMember)
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId, "Original");

        var target = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            ownerId).Value!;

        if (isMember)
        {
            ledger.AddMember(
                actorId,
                LedgerRole.Member,
                ownerId);
        }

        var expected = isMember ? LedgerErrors.Forbidden : LedgerErrors.NotFound;

        // Act
        var update = ledger.Update(
            "Updated",
            null,
            "USD",
            actorId);

        var change = ledger.ChangeMemberRole(
            actorId,
            target.Id,
            LedgerRole.Owner);

        var removal = ledger.RemoveMember(actorId, target.Id);

        var deletion = ledger.Delete(actorId);

        // Assert
        Assert.Equal(expected, update.Error);
        Assert.Equal(expected, change.Error);
        Assert.Equal(expected, removal.Error);
        Assert.Equal(expected, deletion.Error);
        Assert.Equal("Original", ledger.Name);
        Assert.Null(ledger.DeletedAt);
        Assert.Equal(LedgerRole.Member, target.Role);
        Assert.Null(target.DeletedAt);
    }

    [Theory]
    [InlineData(LedgerRole.Owner, LedgerRole.Member, false, false)]
    [InlineData(LedgerRole.Owner, LedgerRole.Member, true, true)]
    [InlineData(LedgerRole.Member, LedgerRole.Owner, false, true)]
    [InlineData(LedgerRole.Owner, LedgerRole.Owner, false, true)]
    public void ChangeMemberRole_ProtectsLastOwner(
        LedgerRole current,
        LedgerRole requested,
        bool hasAnotherOwner,
        bool allowed)
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(actorId);

        var actor = ledger.Members.Single();

        var member = current == LedgerRole.Owner
            ? actor
            : ledger.AddMember(
                Guid.NewGuid(),
                current,
                actorId).Value!;

        if (hasAnotherOwner)
        {
            ledger.AddMember(
                Guid.NewGuid(),
                LedgerRole.Owner,
                actorId);
        }

        // Act
        var result = ledger.ChangeMemberRole(
            actorId,
            member.Id,
            requested);

        // Assert
        Assert.Equal(allowed, result.IsSuccess);
        Assert.Equal(allowed ? requested : current, member.Role);
        Assert.Equal(allowed ? actorId : null, member.UpdatedBy);

        if (!allowed)
        {
            Assert.Equal(LedgerMemberErrors.LastOwner, result.Error);
        }
    }

    [Fact]
    public void ChangeMemberRole_RejectsInvalidRole_WithoutChangingMember()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId);

        var member = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            ownerId).Value!;

        // Act
        var result = ledger.ChangeMemberRole(
            ownerId,
            member.Id,
            (LedgerRole)99);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMemberErrors.InvalidRole, result.Error);
        Assert.Equal(LedgerRole.Member, member.Role);
        Assert.Null(member.UpdatedAt);
    }

    [Theory]
    [InlineData(LedgerRole.Owner, false, false)]
    [InlineData(LedgerRole.Owner, true, true)]
    [InlineData(LedgerRole.Member, false, true)]
    public void RemoveMember_ProtectsLastOwner(LedgerRole role, bool hasAnotherOwner, bool allowed)
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(actorId);

        var member = role == LedgerRole.Owner
            ? ledger.Members.Single()
            : ledger.AddMember(
                Guid.NewGuid(),
                role,
                actorId).Value!;

        if (hasAnotherOwner)
        {
            ledger.AddMember(
                Guid.NewGuid(),
                LedgerRole.Owner,
                actorId);
        }

        // Act
        var result = ledger.RemoveMember(actorId, member.Id);

        // Assert
        Assert.Equal(allowed, result.IsSuccess);
        Assert.Equal(allowed, member.DeletedAt.HasValue);
        Assert.Equal(allowed ? actorId : null, member.DeletedBy);

        if (!allowed)
        {
            Assert.Equal(LedgerMemberErrors.LastOwner, result.Error);
        }
    }

    [Fact]
    public void MemberOperations_ReturnNotFound_WhenMemberIsNotActive()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId);

        var removed = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            ownerId).Value!;

        ledger.RemoveMember(ownerId, removed.Id);

        // Act
        var change = ledger.ChangeMemberRole(
            ownerId,
            removed.Id,
            LedgerRole.Owner);

        var removal = ledger.RemoveMember(ownerId, Guid.NewGuid());

        // Assert
        Assert.Equal(LedgerMemberErrors.NotFound, change.Error);
        Assert.Equal(LedgerMemberErrors.NotFound, removal.Error);
        Assert.Equal(LedgerRole.Member, removed.Role);
    }

    [Fact]
    public void AddMember_RejectsDuplicateActiveMembership()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId);

        // Act
        var result = ledger.AddMember(
            ownerId,
            LedgerRole.Member,
            ownerId);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMemberErrors.AlreadyMember, result.Error);
        Assert.Single(ledger.Members);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AddMember_RejectsMemberAndNonmemberActor_WithoutAddingMember(bool isMember)
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId);

        if (isMember)
        {
            ledger.AddMember(
                actorId,
                LedgerRole.Member,
                ownerId);
        }

        var memberCount = ledger.Members.Count;

        // Act
        var result = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            actorId);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(isMember ? LedgerErrors.Forbidden : LedgerErrors.NotFound, result.Error);
        Assert.Equal(memberCount, ledger.Members.Count);
    }

    [Fact]
    public void AddMember_AddsMemberWithAudit_WhenActorIsOwner()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId);

        // Act
        var result = ledger.AddMember(
            userId,
            LedgerRole.Member,
            ownerId);

        // Assert
        Assert.True(result.IsSuccess);

        var member = Assert.IsType<LedgerMember>(result.Value);

        Assert.Equal(ledger.Id, member.LedgerId);
        Assert.Equal(userId, member.UserId);
        Assert.Equal(LedgerRole.Member, member.Role);
        Assert.Equal(ownerId, member.CreatedBy);
        Assert.Contains(member, ledger.Members);
    }

    [Fact]
    public void RemoveMemberForAccountDeletion_PreservesExistingOwner()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(userId);

        var departing = ledger.Members.Single();

        var remaining = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Owner,
            userId).Value!;

        // Act
        var result = ledger.RemoveMemberForAccountDeletion(userId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(departing.DeletedAt);
        Assert.Null(ledger.DeletedAt);
        Assert.Equal(LedgerRole.Owner, remaining.Role);
        Assert.Null(remaining.UpdatedAt);
    }

    [Fact]
    public void RemoveMemberForAccountDeletion_PromotesEarliestMemberWithDeterministicTieBreak()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(userId);

        var departing = ledger.Members.Single();

        var later = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            userId).Value!;

        var second = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            userId).Value!;

        var first = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            userId).Value!;

        var removed = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            userId).Value!;

        var timestamp = DateTime.UtcNow;

        SetCreatedAt(first, timestamp);
        SetCreatedAt(second, timestamp);
        SetCreatedAt(later, timestamp.AddMinutes(1));
        SetCreatedAt(removed, timestamp.AddMinutes(-1));
        ledger.RemoveMember(userId, removed.Id);

        // Act
        var result = ledger.RemoveMemberForAccountDeletion(userId);

        // Assert
        Assert.True(result.IsSuccess);
        var promoted = Assert.Single(new[] { first, second, later, removed },
            member => member.Role == LedgerRole.Owner);
        Assert.Equal(new[] { first.Id, second.Id }.Min(), promoted.Id);
        Assert.Equal(userId, promoted.UpdatedBy);
        Assert.NotNull(departing.DeletedAt);
        Assert.Null(ledger.DeletedAt);
    }

    [Fact]
    public void RemoveMemberForAccountDeletion_DeletesLedger_WhenNoMembersRemain()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(userId);

        var departing = ledger.Members.Single();

        // Act
        var result = ledger.RemoveMemberForAccountDeletion(userId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(ledger.DeletedAt);
        Assert.Equal(userId, ledger.DeletedBy);
        Assert.NotNull(departing.DeletedAt);
    }

    [Fact]
    public void RemoveMemberForAccountDeletion_EndsMembership_WhenLedgerIsAlreadyDeleted()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(userId);

        var departing = ledger.Members.Single();

        var member = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            userId).Value!;

        ledger.Delete(userId);

        // Act
        var result = ledger.RemoveMemberForAccountDeletion(userId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(departing.DeletedAt);
        Assert.Equal(LedgerRole.Member, member.Role);
        Assert.Null(member.UpdatedAt);
    }

    [Fact]
    public void RemoveMemberForAccountDeletion_ReturnsNotFound_WhenUserIsNotActiveMember()
    {
        // Arrange
        var ledger = LedgerFixture.CreateLedger(Guid.NewGuid());

        // Act
        var result = ledger.RemoveMemberForAccountDeletion(Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMemberErrors.NotFound, result.Error);
        Assert.Null(ledger.DeletedAt);
    }

    [Fact]
    public void Create_ReturnsLedgerWithAudit_WhenValuesAreValid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var name = new string('n', FinancialFieldLengths.Name);
        var description = new string('d', FinancialFieldLengths.Description);

        // Act
        var result = Ledger.Create(
            name,
            description,
            "EUR",
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        var ledger = Assert.IsType<Ledger>(result.Value);

        Assert.NotEqual(Guid.Empty, ledger.Id);
        Assert.Equal(name, ledger.Name);
        Assert.Equal(description, ledger.Description);
        Assert.Equal("EUR", ledger.Currency);
        Assert.Equal(actorId, ledger.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, ledger.CreatedAt.Kind);
    }

    [Fact]
    public void Create_AddsCreatorAsOwner_WhenValuesAreValid()
    {
        // Arrange
        var ownerId = Guid.NewGuid();

        // Act
        var result = Ledger.Create(
            "Ledger",
            null,
            "EUR",
            ownerId);

        // Assert
        Assert.True(result.IsSuccess);

        var owner = Assert.Single(result.Value!.Members);

        Assert.Equal(result.Value.Id, owner.LedgerId);
        Assert.Equal(ownerId, owner.UserId);
        Assert.Equal(ownerId, owner.CreatedBy);
        Assert.Equal(LedgerRole.Owner, owner.Role);
    }

    [Fact]
    public void Create_ReturnsSuccess_WhenDescriptionIsNull()
    {
        // Arrange
        var actorId = Guid.NewGuid();

        // Act
        var result = Ledger.Create(
            "Ledger",
            null,
            "EUR",
            actorId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.Description);
    }

    [Fact]
    public void Create_ReturnsError_WhenNameIsTooLong()
    {
        // Arrange
        var name = new string('n', FinancialFieldLengths.Name + 1);

        // Act
        var result = Ledger.Create(
            name,
            null,
            "EUR",
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidName, result.Error);
    }

    [Fact]
    public void Create_ReturnsError_WhenDescriptionIsTooLong()
    {
        // Arrange
        var description = new string('d', FinancialFieldLengths.Description + 1);

        // Act
        var result = Ledger.Create(
            "Ledger",
            description,
            "EUR",
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidDescription, result.Error);
    }

    [Theory]
    [InlineData("eur")]
    [InlineData("EU")]
    public void Create_ReturnsError_WhenCurrencyIsInvalid(string currency)
    {
        // Arrange
        var actorId = Guid.NewGuid();

        // Act
        var result = Ledger.Create(
            "Ledger",
            null,
            currency,
            actorId);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidCurrency, result.Error);
    }

    [Theory]
    [InlineData(LedgerRole.Owner)]
    [InlineData(LedgerRole.Member)]
    public void EnsureCanRecord_ReturnsSuccess_WhenActorIsActiveMember(LedgerRole role)
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(actorId, role);

        // Act
        var result = ledger.EnsureCanRecord(actorId);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void EnsureCanRecord_ReturnsNotFound_WhenActorIsNotActiveMember()
    {
        // Arrange
        var formerMemberId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(formerMemberId, LedgerRole.Member);

        ledger.RemoveMemberForAccountDeletion(formerMemberId);

        // Act
        var nonmember = ledger.EnsureCanRecord(Guid.NewGuid());
        var formerMember = ledger.EnsureCanRecord(formerMemberId);

        // Assert
        Assert.True(nonmember.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, nonmember.Error);
        Assert.True(formerMember.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, formerMember.Error);
    }

    [Fact]
    public void EnsureCanRecord_ReturnsNotFound_WhenLedgerIsDeleted()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(ownerId, LedgerRole.Owner);

        ledger.Delete(ownerId);

        // Act
        var result = ledger.EnsureCanRecord(ownerId);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, result.Error);
    }

    [Fact]
    public void EnsureCanChangeMovement_ReturnsSuccess_WhenActorIsOwner()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(ownerId, LedgerRole.Owner);

        // Act
        var otherCreator = ledger.EnsureCanChangeMovement(ownerId, Guid.NewGuid());
        var unknownCreator = ledger.EnsureCanChangeMovement(ownerId, null);

        // Assert
        Assert.True(otherCreator.IsSuccess);
        Assert.True(unknownCreator.IsSuccess);
    }

    [Fact]
    public void EnsureCanChangeMovement_ReturnsSuccess_WhenMemberIsCreator()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(memberId, LedgerRole.Member);

        // Act
        var result = ledger.EnsureCanChangeMovement(memberId, memberId);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void EnsureCanChangeMovement_ReturnsForbidden_WhenMemberIsNotCreator()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(memberId, LedgerRole.Member);

        // Act
        var otherCreator = ledger.EnsureCanChangeMovement(memberId, Guid.NewGuid());
        var unknownCreator = ledger.EnsureCanChangeMovement(memberId, null);

        // Assert
        Assert.True(otherCreator.IsFailure);
        Assert.Equal(TransactionErrors.Forbidden, otherCreator.Error);
        Assert.True(unknownCreator.IsFailure);
        Assert.Equal(TransactionErrors.Forbidden, unknownCreator.Error);
    }

    [Fact]
    public void EnsureCanChangeMovement_ReturnsNotFound_WhenCreatorIsNotActiveMember()
    {
        // Arrange
        var formerMemberId = Guid.NewGuid();
        var nonmemberId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(formerMemberId, LedgerRole.Member);

        ledger.RemoveMemberForAccountDeletion(formerMemberId);

        // Act
        var formerMember = ledger.EnsureCanChangeMovement(formerMemberId, formerMemberId);
        var nonmember = ledger.EnsureCanChangeMovement(nonmemberId, nonmemberId);

        // Assert
        Assert.True(formerMember.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, formerMember.Error);
        Assert.True(nonmember.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, nonmember.Error);
    }

    [Fact]
    public void EnsureCanChangeMovement_ReturnsNotFound_WhenLedgerIsDeleted()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(ownerId, LedgerRole.Owner);

        ledger.Delete(ownerId);

        // Act
        var result = ledger.EnsureCanChangeMovement(ownerId, ownerId);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, result.Error);
    }

    private static void SetCreatedAt(AuditableEntity entity, DateTime createdAt)
    {
        typeof(AuditableEntity).GetProperty(nameof(AuditableEntity.CreatedAt))!.SetValue(entity, createdAt);
    }
}
