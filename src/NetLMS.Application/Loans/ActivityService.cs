using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Loans;

// Returns count copies, whatever their outcome; entries and exits, the stock movements signed by hand
public sealed record ActivityDayResponse(DateOnly Date, long Loans, long Returns, long Entries, long Exits);

public sealed class ActivityService(IAppDbContext db, TimeProvider time)
{
    // A year drawn by weeks, as a calendar heatmap does
    private const int MaxDays = 53 * 7;

    // Days are the library's; to defaults to today and from to a year before it. Days without
    // activity are left out.
    public async Task<List<ActivityDayResponse>> FindByDayAsync(long libraryId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        TimeZoneInfo zone = await db.ZoneOfLibraryAsync(libraryId, cancellationToken);
        DateOnly last = to ?? LibraryTime.Today(time.GetUtcNow(), zone);
        DateOnly first = from ?? last.AddYears(-1).AddDays(1);
        if (first > last)
        {
            throw new BadRequestException("from must not be after to");
        }
        if (last.DayNumber - first.DayNumber >= MaxDays)
        {
            throw new BadRequestException($"The range spans at most {MaxDays} days");
        }
        DateTimeOffset start = LibraryTime.StartOfDay(first, zone);
        DateTimeOffset end = LibraryTime.StartOfDay(last.AddDays(1), zone);

        // Grouped here by day: SQL Server's AT TIME ZONE only knows Windows zone names, not the IANA ones
        // institutions use
        SortedDictionary<DateOnly, long[]> days = [];
        void Count(IEnumerable<DateTimeOffset> instants, int column)
        {
            foreach (DateTimeOffset at in instants)
            {
                DateOnly day = LibraryTime.Today(at, zone);
                if (!days.TryGetValue(day, out long[]? counts))
                {
                    days[day] = counts = new long[4];
                }
                counts[column]++;
            }
        }
        Count(await db.Loans
            .Where(loan => loan.LibraryId == libraryId && loan.CreatedAt >= start && loan.CreatedAt < end)
            .Select(loan => loan.CreatedAt)
            .ToListAsync(cancellationToken), 0);
        Count(await db.LoanLines
            .Where(line => line.Loan.LibraryId == libraryId && line.ResolvedAt >= start && line.ResolvedAt < end)
            .Select(line => line.ResolvedAt!.Value)
            .ToListAsync(cancellationToken), 1);
        // A loan's own exits already count as its returns
        var movements = await db.StockMovements
            .Where(movement => movement.LibraryId == libraryId && movement.CreatedAt >= start && movement.CreatedAt < end)
            .Where(movement => !movement.Lines.Any(line => line.LoanLineId != null))
            .Select(movement => new { movement.CreatedAt, movement.Type })
            .ToListAsync(cancellationToken);
        Count(movements.Where(movement => movement.Type == MovementType.Entry).Select(movement => movement.CreatedAt), 2);
        Count(movements.Where(movement => movement.Type == MovementType.Exit).Select(movement => movement.CreatedAt), 3);

        return [.. days.Select(day => new ActivityDayResponse(day.Key, day.Value[0], day.Value[1], day.Value[2], day.Value[3]))];
    }
}
