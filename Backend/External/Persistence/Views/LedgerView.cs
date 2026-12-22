using Application.Abstractions.Database;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Domain.Entities.Ledgers;
using Microsoft.EntityFrameworkCore;
using Persistence.Extensions;

namespace Persistence.Views;

internal sealed class LedgerView : ILedgerView
{
    private readonly IApplicationDbContext _context;

    public LedgerView(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CursorPage<LedgerDto>> GetPageForUserAsync(
        Guid userId,
        int pageSize,
        Guid? cursor,
        CancellationToken cancellationToken)
    {
        var ledgers = ActiveLedgers();

        if (cursor is { } after)
        {
            ledgers = ledgers.Where(ledger => ledger.Id > after);
        }

        return await ToLedgerDtos(ledgers, userId)
            .ToCursorPageAsync(
                pageSize,
                ledger => ledger.Id,
                cancellationToken);
    }

    public async Task<LedgerDto?> GetForUserAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var ledgers = ActiveLedgers()
            .Where(ledger => ledger.Id == ledgerId);

        return await ToLedgerDtos(ledgers, userId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CursorPage<LedgerMemberDto>> GetMembersPageForUserAsync(
        Guid ledgerId,
        Guid userId,
        int pageSize,
        Guid? cursor,
        CancellationToken cancellationToken)
    {
        var activeMembers = ActiveMembers();
        var pageMembers = activeMembers;

        if (cursor is { } after)
        {
            pageMembers = pageMembers.Where(member => member.Id > after);
        }

        var members =
            from
                ledger in ActiveLedgers()
            join
                member in pageMembers on ledger.Id equals member.LedgerId
            where
                ledger.Id == ledgerId &&
                activeMembers.Any(caller =>
                    caller.LedgerId == ledger.Id &&
                    caller.UserId == userId)
            orderby
                member.Id
            select new LedgerMemberDto(
                member.Id,
                member.UserId,
                member.Role,
                member.CreatedAt);

        return await members
            .ToCursorPageAsync(
                pageSize,
                member => member.Id,
                cancellationToken);
    }

    private IQueryable<Ledger> ActiveLedgers()
    {
        return _context.Ledgers.Where(ledger => !ledger.DeletedAt.HasValue);
    }

    private IQueryable<LedgerMember> ActiveMembers()
    {
        return _context.LedgerMembers.Where(member =>
            !member.DeletedAt.HasValue &&
            _context.Users.Any(user =>
                user.Id == member.UserId &&
                !user.DeletedAt.HasValue));
    }

    private IQueryable<LedgerDto> ToLedgerDtos(IQueryable<Ledger> ledgers, Guid userId)
    {
        return from
                ledger in ledgers
            join
                member in ActiveMembers() on ledger.Id equals member.LedgerId
            where
                member.UserId == userId
            orderby
                ledger.Id
            select new LedgerDto(
                ledger.Id,
                ledger.Name,
                ledger.Description,
                ledger.Currency,
                member.Role);
    }
}
