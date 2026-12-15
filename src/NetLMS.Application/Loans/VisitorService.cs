using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

public sealed class VisitorService(IAppDbContext db, TimeProvider time, VisitorRuleService rules)
{
    private static readonly SortFields<Visitor> Sort = new SortFields<Visitor>()
        .Add("id", visitor => visitor.Id)
        .Add("name", visitor => visitor.Name);

    // With a library, each one carries the copies ever lent to them there. Only this page's visitors,
    // already the institution's, are counted, so another institution's library just counts none.
    public async Task<PagedResponse<VisitorResponse>> FindAllAsync(
        long institutionId, VisitorFilter filter, long? loansLibraryId, PageRequest page, CancellationToken cancellationToken)
    {
        DateTimeOffset now = time.GetUtcNow();
        PagedResponse<Visitor> visitors = await WithRules(Matching(institutionId, filter, now))
            .SortBy(page, Sort, "name", "id")
            .ToPageAsync(page, cancellationToken);
        long[] ids = [.. visitors.Content.Select(visitor => visitor.Id)];
        Dictionary<long, Reputation> reputations = await db.VisitorStats(now)
            .Where(stats => stats.InstitutionId == institutionId && ids.Contains(stats.VisitorId))
            .ToDictionaryAsync(stats => stats.VisitorId, stats => stats.Reputation, cancellationToken);
        Dictionary<long, long> copies = loansLibraryId is long libraryId
            ? await db.LoanLines
                .Where(line => line.Loan.LibraryId == libraryId && ids.Contains(line.Loan.LoanedToId))
                .GroupBy(line => line.Loan.LoanedToId)
                .Select(lines => new { VisitorId = lines.Key, Count = lines.LongCount() })
                .ToDictionaryAsync(count => count.VisitorId, count => count.Count, cancellationToken)
            : [];
        return visitors.Map(visitor => visitor.ToResponse(
            reputations[visitor.Id], loansLibraryId is null ? null : copies.GetValueOrDefault(visitor.Id)));
    }

    // The whole filtered list, not just a page of it
    public async Task<VisitorCountResponse> SummarizeAsync(long institutionId, VisitorFilter filter, CancellationToken cancellationToken)
    {
        DateTimeOffset now = time.GetUtcNow();
        IQueryable<Visitor> matching = Matching(institutionId, filter, now);
        IQueryable<VisitorStats> stats = db.VisitorStats(now)
            .Where(stats => stats.InstitutionId == institutionId && matching.Any(visitor => visitor.Id == stats.VisitorId));
        Dictionary<Reputation, long> byReputation = await stats
            .GroupBy(stats => stats.Reputation)
            .Select(group => new { Reputation = group.Key, Count = group.LongCount() })
            .ToDictionaryAsync(count => count.Reputation, count => count.Count, cancellationToken);
        return new(
            await matching.LongCountAsync(cancellationToken),
            Enum.GetValues<Reputation>().ToDictionary(reputation => reputation, byReputation.GetValueOrDefault),
            await stats.LongCountAsync(stats => stats.IncidentPoints > 0, cancellationToken),
            await stats.LongCountAsync(stats => stats.OverdueLoans > 0, cancellationToken));
    }

    public async Task<VisitorDetailResponse> FindOneAsync(long institutionId, long id, CancellationToken cancellationToken)
    {
        Visitor visitor = await FindAsync(institutionId, id, cancellationToken);
        DateTimeOffset now = time.GetUtcNow();
        List<ReputationHistoryResponse> history = await db.VisitorHistoryByLibrary(now)
            .Where(history => history.InstitutionId == institutionId && history.VisitorId == id)
            .OrderBy(history => history.Library == null)
            .ThenBy(history => history.Library!.Name)
            .Select(history => new ReputationHistoryResponse(
                history.Library == null ? null : new LibraryRef(history.Library.Id, history.Library.Name),
                history.Resolved,
                history.Late,
                history.Damaged,
                history.Lost,
                history.IncidentPoints))
            .ToListAsync(cancellationToken);
        return new(
            visitor.Id,
            visitor.Name,
            visitor.Role.ToResponse(),
            visitor.Grade?.ToResponse(),
            visitor.Active,
            await ReputationOfAsync(institutionId, id, cancellationToken),
            history,
            await OpenLoansAsync(id, now, cancellationToken));
    }

    public async Task<VisitorResponse> CreateAsync(long institutionId, VisitorRequest request, CancellationToken cancellationToken)
    {
        Visitor visitor = new() { InstitutionId = institutionId, Name = request.Name! };
        await ApplyAsync(visitor, request, cancellationToken);
        db.Visitors.Add(visitor);
        await db.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(visitor, cancellationToken);
    }

    public async Task<VisitorResponse> EditAsync(long institutionId, long id, VisitorRequest request, CancellationToken cancellationToken)
    {
        Visitor visitor = await FindAsync(institutionId, id, cancellationToken);
        await ApplyAsync(visitor, request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(visitor, cancellationToken);
    }

    public async Task<VisitorResponse> SetActiveAsync(long institutionId, long id, bool active, CancellationToken cancellationToken)
    {
        Visitor visitor = await FindAsync(institutionId, id, cancellationToken);
        if (!active && await db.LoanLines.AnyAsync(line => line.Loan.LoanedToId == id && line.ResolvedAt == null, cancellationToken))
        {
            throw new ConflictException(ErrorCodes.VisitorHasOpenLoans, "This visitor still has copies on loan; resolve them before deactivating");
        }
        visitor.Active = active;
        await RequireNameAvailableAsync(visitor, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(visitor, cancellationToken);
    }

    internal async Task<Reputation> ReputationOfAsync(long institutionId, long visitorId, CancellationToken cancellationToken)
    {
        return await db.VisitorStats(time.GetUtcNow())
            .Where(stats => stats.InstitutionId == institutionId && stats.VisitorId == visitorId)
            .Select(stats => stats.Reputation)
            .FirstAsync(cancellationToken);
    }

    internal Task<List<OpenLoansResponse>> OpenLoansAsync(long visitorId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        return db.VisitorOpenLoansByLibrary(now)
            .Where(open => open.VisitorId == visitorId)
            .OrderBy(open => open.Library.Name)
            .Select(open => new OpenLoansResponse(new LibraryRef(open.Library.Id, open.Library.Name), open.Open, open.Overdue, open.Blocking))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Visitor> Matching(long institutionId, VisitorFilter filter, DateTimeOffset now)
    {
        IQueryable<Visitor> query = db.Visitors
            .Where(visitor => visitor.InstitutionId == institutionId && visitor.Active == filter.Active)
            .Where(visitor => filter.RoleId == null || visitor.RoleId == filter.RoleId)
            .Where(visitor => filter.GradeId == null || visitor.GradeId == filter.GradeId);
        if (filter.Search is string search)
        {
            query = query.Where(visitor => visitor.Name.Contains(search));
        }
        if (filter.Reputation is not { Length: > 0 } && filter.HasIncidents is null && filter.HasOverdueLoans is null)
        {
            return query;
        }
        // A constant institution lets the functions filter before they aggregate
        IQueryable<VisitorStats> stats = db.VisitorStats(now).Where(stats => stats.InstitutionId == institutionId);
        if (filter.Reputation is { Length: > 0 } reputations)
        {
            stats = stats.Where(stats => reputations.Contains(stats.Reputation));
        }
        if (filter.HasIncidents is bool incidents)
        {
            stats = incidents ? stats.Where(stats => stats.IncidentPoints > 0) : stats.Where(stats => stats.IncidentPoints == 0);
        }
        if (filter.HasOverdueLoans is bool overdue)
        {
            stats = overdue ? stats.Where(stats => stats.OverdueLoans > 0) : stats.Where(stats => stats.OverdueLoans == 0);
        }
        return query.Where(visitor => stats.Any(stats => stats.VisitorId == visitor.Id));
    }

    private async Task<VisitorResponse> ToResponseAsync(Visitor visitor, CancellationToken cancellationToken)
    {
        return visitor.ToResponse(await ReputationOfAsync(visitor.InstitutionId, visitor.Id, cancellationToken));
    }

    private async Task ApplyAsync(Visitor visitor, VisitorRequest request, CancellationToken cancellationToken)
    {
        VisitorRole role = await rules.FindRoleAsync(visitor.InstitutionId, request.RoleId!.Value, cancellationToken);
        visitor.Grade = (role.RequiresGrade, request.GradeId) switch
        {
            (false, null) => null,
            (false, _) => throw new BadRequestException("Visitors with this role do not have a school grade"),
            (true, null) => throw new BadRequestException("Visitors with this role must have a school grade"),
            (true, long gradeId) => await rules.FindGradeAsync(visitor.InstitutionId, gradeId, cancellationToken),
        };
        visitor.Role = role;
        visitor.Name = request.Name!;
        await RequireNameAvailableAsync(visitor, cancellationToken);
    }

    private static IQueryable<Visitor> WithRules(IQueryable<Visitor> visitors)
    {
        return visitors.Include(visitor => visitor.Role).Include(visitor => visitor.Grade);
    }

    private async Task<Visitor> FindAsync(long institutionId, long id, CancellationToken cancellationToken)
    {
        return await WithRules(db.Visitors).FirstOrDefaultAsync(visitor => visitor.Id == id && visitor.InstitutionId == institutionId, cancellationToken)
            ?? throw new NotFoundException("Visitor not found");
    }

    // Only active visitors need a name their grade does not repeat
    private async Task RequireNameAvailableAsync(Visitor visitor, CancellationToken cancellationToken)
    {
        if (!visitor.Active)
        {
            return;
        }
        long? gradeId = visitor.Grade?.Id;
        bool taken = await db.Visitors.AnyAsync(
            other => other.InstitutionId == visitor.InstitutionId && other.GradeId == gradeId && other.Name == visitor.Name
                && other.Active && other.Id != visitor.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException(gradeId is null
                ? $"Another active visitor without a grade is already named \"{visitor.Name}\"; rename one of them"
                : $"Another active student in this grade is already named \"{visitor.Name}\"; rename one of them");
        }
    }
}
