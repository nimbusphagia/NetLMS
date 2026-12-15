using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Inventory;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

// Each operation is a single save, so the loan and its copies change together or not at all
public sealed class LoanService(IAppDbContext db, ICurrentAccount current, TimeProvider time, IInventoryApi inventory, VisitorService visitors)
{
    private static readonly SortFields<Loan> Sort = new SortFields<Loan>()
        .Add("id", loan => loan.Id)
        .Add("createdAt", loan => loan.CreatedAt)
        .Add("expiresBy", loan => loan.ExpiresBy);

    public async Task<PagedResponse<LoanSummaryResponse>> FindAllAsync(long libraryId, LoanFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        if (filter.CreatedFrom > filter.CreatedTo)
        {
            throw new BadRequestException("createdFrom must not be after createdTo");
        }
        DateTimeOffset now = time.GetUtcNow();
        TimeZoneInfo zone = await db.ZoneOfLibraryAsync(libraryId, cancellationToken);
        PagedResponse<Loan> loans = await WithDetail(Matching(libraryId, filter, now, zone))
            .SortBy(page, Sort, "createdAt,desc", "id,desc")
            .ToPageAsync(page, cancellationToken);
        Dictionary<long, string> labels = await inventory.GetLabelTextsAsync([.. loans.Content.SelectMany(loan => loan.Lines).Select(line => line.CopyId)], cancellationToken);
        return loans.Map(loan => Summary(loan, now, zone, labels));
    }

    // The whole library's loans, not just a page of them
    public async Task<LoanCountResponse> SummarizeAsync(long libraryId, CancellationToken cancellationToken)
    {
        DateTimeOffset now = time.GetUtcNow();
        TimeZoneInfo zone = await db.ZoneOfLibraryAsync(libraryId, cancellationToken);
        Task<long> Count(LoanStatus status) =>
            Matching(libraryId, new(null, null, [status], null, null), now, zone).LongCountAsync(cancellationToken);
        return new(await Count(LoanStatus.Open), await Count(LoanStatus.Overdue), await Count(LoanStatus.Closed));
    }

    public async Task<LoanDetailResponse> FindOneAsync(long libraryId, long loanId, CancellationToken cancellationToken)
    {
        Loan loan = await WithDetail(db.Loans)
            .Include(loan => loan.LoanedTo.Role)
            .Include(loan => loan.LoanedTo.Grade)
            .FirstOrDefaultAsync(loan => loan.Id == loanId && loan.LibraryId == libraryId, cancellationToken)
            ?? throw new NotFoundException("Loan not found in this library");
        Dictionary<long, string> labels = await inventory.GetLabelTextsAsync([.. loan.Lines.Select(line => line.CopyId)], cancellationToken);
        List<LoanLineDetailResponse> lines = [.. loan.Lines.Select(line => Line(line, labels))];
        Reputation reputation = await visitors.ReputationOfAsync(loan.LoanedTo.InstitutionId, loan.LoanedToId, cancellationToken);
        return new(
            loan.Id,
            libraryId,
            loan.LoanedTo.ToResponse(reputation),
            loan.LoanedById,
            loan.LoanedBy.FullName,
            loan.CreatedAt,
            loan.ExpiresBy,
            Status(lines, loan.ExpiresBy, time.GetUtcNow()),
            loan.Notes,
            lines);
    }

    public async Task<LoanResponse> CreateAsync(long libraryId, LoanRequest request, CancellationToken cancellationToken)
    {
        IReadOnlyList<long> copyIds = request.CopyIds!;
        if (copyIds.Distinct().Count() != copyIds.Count)
        {
            throw new BadRequestException("The same copy appears more than once in the request");
        }
        long institutionId = await db.Libraries.Where(library => library.Id == libraryId).Select(library => library.InstitutionId).FirstAsync(cancellationToken);
        Visitor visitor = await db.Visitors
            .Include(visitor => visitor.Role)
            .FirstOrDefaultAsync(visitor => visitor.Id == request.VisitorId && visitor.InstitutionId == institutionId, cancellationToken)
            ?? throw new NotFoundException("Visitor not found");
        if (!visitor.Active)
        {
            throw new BadRequestException("This visitor is inactive");
        }

        // Counted across the institution's libraries, like the reputation; the errors list them so the
        // client can point to the library holding the copies
        DateTimeOffset now = time.GetUtcNow();
        VisitorRole role = visitor.Role;
        List<OpenLoansResponse> openLoans = await visitors.OpenLoansAsync(visitor.Id, now, cancellationToken);
        Dictionary<string, object?> details = new() { ["openLoans"] = openLoans };
        long blocking = openLoans.Sum(open => open.Blocking);
        if (blocking >= role.OverdueBlockThreshold)
        {
            throw new ConflictException(
                ErrorCodes.OverdueLoans,
                $"The visitor has {blocking} copy(ies) overdue beyond the role's {role.GraceDays} grace day(s) ({ByLibrary(openLoans, open => open.Blocking)}); return them first",
                details);
        }
        long onLoan = openLoans.Sum(open => open.Open);
        if (onLoan + copyIds.Count > role.MaxActiveLoans)
        {
            throw new ConflictException(
                ErrorCodes.LoanLimitExceeded,
                $"Loan limit exceeded: the visitor has {onLoan} open loan(s) ({ByLibrary(openLoans, open => open.Open)}) and the maximum is {role.MaxActiveLoans}",
                details);
        }

        TimeZoneInfo zone = await db.ZoneOfLibraryAsync(libraryId, cancellationToken);
        DateOnly dueDay = LibraryTime.Today(now, zone).AddDays(role.MaxDays);
        await inventory.ReserveForLoanAsync(libraryId, copyIds, current.Role <= AccountRole.Librarian, cancellationToken);
        Loan loan = new()
        {
            LibraryId = libraryId,
            LoanedById = current.Id,
            LoanedTo = visitor,
            ExpiresBy = LibraryTime.StartOfDay(dueDay.AddDays(1), zone) - TimeSpan.FromMicroseconds(1),
            Notes = request.Notes,
        };
        loan.Lines.AddRange(copyIds.Select(copyId => new LoanLine { CopyId = copyId }));
        db.Loans.Add(loan);
        // Two loans to the same visitor at once would each pass the limit; touching the visitor makes
        // the second fail on its RowVersion
        db.Entry(visitor).Property(visitor => visitor.UpdatedAt).IsModified = true;
        await db.SaveChangesAsync(cancellationToken);
        return new(
            loan.Id,
            libraryId,
            visitor.Id,
            loan.CreatedAt,
            loan.ExpiresBy,
            loan.Notes,
            [.. loan.Lines.Select(line => new LoanLineResponse(line.Id, line.CopyId, line.ResolvedAt, line.Outcome))]);
    }

    public async Task<LoanDetailResponse> ResolveAsync(long libraryId, long loanId, LoanResolutionRequest request, CancellationToken cancellationToken)
    {
        IReadOnlyList<LineResolution> resolutions = request.Lines!;
        if (resolutions.CountBy(resolution => resolution.LineId!.Value).FirstOrDefault(count => count.Value > 1) is { Value: > 1 } repeated)
        {
            throw new BadRequestException($"Line {repeated.Key} appears more than once");
        }
        // Both take the copy out of stock, which is an exit
        if (resolutions.Any(resolution => resolution.Outcome is LoanOutcome.Lost or LoanOutcome.Discarded) && current.Role > AccountRole.Librarian)
        {
            throw new ForbiddenException(ErrorCodes.Requires("Librarian"), "Only a librarian can resolve a loan as lost or discarded");
        }
        Loan loan = await db.Loans.FirstOrDefaultAsync(loan => loan.Id == loanId && loan.LibraryId == libraryId, cancellationToken)
            ?? throw new NotFoundException("Loan not found in this library");
        long[] lineIds = [.. resolutions.Select(resolution => resolution.LineId!.Value)];
        Dictionary<long, LoanLine> lines = await db.LoanLines
            .Where(line => line.LoanId == loanId && lineIds.Contains(line.Id))
            .ToDictionaryAsync(line => line.Id, cancellationToken);
        foreach (long id in lineIds)
        {
            LoanLine line = lines.GetValueOrDefault(id) ?? throw new NotFoundException($"Line {id} not found in this loan");
            if (line.ResolvedAt is not null)
            {
                throw new ConflictException($"Line {id} is already resolved");
            }
        }

        // By copy id, the lines resolved with the outcome
        Dictionary<long, long> With(LoanOutcome outcome) => resolutions
            .Where(resolution => resolution.Outcome == outcome)
            .ToDictionary(resolution => lines[resolution.LineId!.Value].CopyId, resolution => resolution.LineId!.Value);
        foreach (LoanOutcome outcome in Enum.GetValues<LoanOutcome>())
        {
            Dictionary<long, long> copies = With(outcome);
            if (copies.Count == 0)
            {
                continue;
            }
            await (outcome switch
            {
                LoanOutcome.Returned => inventory.ReleaseFromLoanAsync(libraryId, [.. copies.Keys], false, request.Notes, cancellationToken),
                LoanOutcome.ReturnedDamaged => inventory.ReleaseFromLoanAsync(libraryId, [.. copies.Keys], true, request.Notes, cancellationToken),
                LoanOutcome.Lost => inventory.RegisterLoanExitAsync(libraryId, MovementReason.Loss, copies, request.Notes, cancellationToken),
                _ => inventory.RegisterLoanExitAsync(libraryId, MovementReason.Damage, copies, request.Notes, cancellationToken),
            });
        }

        DateTimeOffset now = time.GetUtcNow();
        int daysLate = loan.DaysLateAt(now, await db.ZoneOfLibraryAsync(libraryId, cancellationToken));
        foreach (LineResolution resolution in resolutions)
        {
            lines[resolution.LineId!.Value].Resolve(resolution.Outcome!.Value, now, current.Id, daysLate);
        }
        await db.SaveChangesAsync(cancellationToken);
        return await FindOneAsync(libraryId, loanId, cancellationToken);
    }

    private IQueryable<Loan> Matching(long libraryId, LoanFilter filter, DateTimeOffset now, TimeZoneInfo zone)
    {
        IQueryable<Loan> loans = db.Loans.Where(loan => loan.LibraryId == libraryId);
        if (filter.VisitorId is long visitorId)
        {
            loans = loans.Where(loan => loan.LoanedToId == visitorId);
        }
        if (filter.VisitorName is string name)
        {
            loans = loans.Where(loan => loan.LoanedTo.Name.Contains(name));
        }
        if (filter.CreatedFrom is DateOnly from)
        {
            DateTimeOffset start = LibraryTime.StartOfDay(from, zone);
            loans = loans.Where(loan => loan.CreatedAt >= start);
        }
        if (filter.CreatedTo is DateOnly to)
        {
            DateTimeOffset end = LibraryTime.StartOfDay(to.AddDays(1), zone);
            loans = loans.Where(loan => loan.CreatedAt < end);
        }
        if (filter.Status is { Length: > 0 } statuses)
        {
            bool open = statuses.Contains(LoanStatus.Open);
            bool overdue = statuses.Contains(LoanStatus.Overdue);
            bool closed = statuses.Contains(LoanStatus.Closed);
            loans = loans.Where(loan =>
                (closed && !loan.Lines.Any(line => line.ResolvedAt == null))
                || (overdue && loan.Lines.Any(line => line.ResolvedAt == null) && loan.ExpiresBy < now)
                || (open && loan.Lines.Any(line => line.ResolvedAt == null) && loan.ExpiresBy >= now));
        }
        return loans;
    }

    private static IQueryable<Loan> WithDetail(IQueryable<Loan> loans)
    {
        return loans
            .Include(loan => loan.LoanedTo)
            .Include(loan => loan.LoanedBy)
            .Include(loan => loan.Lines.OrderBy(line => line.Id)).ThenInclude(line => line.Copy).ThenInclude(copy => copy.Book)
            .Include(loan => loan.Lines).ThenInclude(line => line.ResolvedBy);
    }

    private static LoanSummaryResponse Summary(Loan loan, DateTimeOffset now, TimeZoneInfo zone, Dictionary<long, string> labels)
    {
        List<LoanLineDetailResponse> lines = [.. loan.Lines.Select(line => Line(line, labels))];
        int open = lines.Count(line => line.ResolvedAt is null);
        return new(
            loan.Id,
            loan.LibraryId,
            loan.LoanedToId,
            loan.LoanedTo.Name,
            loan.LoanedById,
            loan.LoanedBy.FullName,
            loan.LoanedBy.Role,
            loan.CreatedAt,
            loan.ExpiresBy,
            Status(lines, loan.ExpiresBy, now),
            open > 0 ? loan.DaysLateAt(now, zone) : lines.Max(line => line.DaysLate) ?? 0,
            lines.Count,
            open,
            loan.Notes,
            lines);
    }

    private static LoanStatus Status(List<LoanLineDetailResponse> lines, DateTimeOffset expiresBy, DateTimeOffset now)
    {
        return lines.All(line => line.ResolvedAt is not null) ? LoanStatus.Closed
            : expiresBy < now ? LoanStatus.Overdue
            : LoanStatus.Open;
    }

    // Labels by copy id: the one stuck on it or the one it should show
    private static LoanLineDetailResponse Line(LoanLine line, Dictionary<long, string> labels)
    {
        return new(
            line.Id,
            line.CopyId,
            line.Copy.BookId,
            line.Copy.Book.Title,
            line.Copy.Iteration,
            labels.GetValueOrDefault(line.CopyId),
            line.Copy.IsDamaged,
            line.ResolvedAt,
            line.ResolvedById,
            line.ResolvedBy?.FullName,
            line.Outcome,
            line.DaysLate);
    }

    // "2 in Annex, 1 in Main"
    private static string ByLibrary(List<OpenLoansResponse> openLoans, Func<OpenLoansResponse, long> count)
    {
        return string.Join(", ", openLoans.Where(open => count(open) > 0).Select(open => $"{count(open)} in {open.Library.Name}"));
    }
}
