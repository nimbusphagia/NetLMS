using NetLMS.Domain.Accounts;
using NetLMS.Domain.Inventory;

namespace NetLMS.Domain.Loans;

// Copies lent together to a visitor; each line is resolved on its own
public sealed class Loan : Entity
{
    public long LibraryId { get; init; }

    public Library Library { get; private set; } = null!;

    public long LoanedById { get; init; }

    public Account LoanedBy { get; private set; } = null!;

    public long LoanedToId { get; private set; }

    public Visitor LoanedTo { get; init; } = null!;

    // The last instant of the due day in the institution's time zone
    public DateTimeOffset ExpiresBy { get; init; }

    public string? Notes { get; init; }

    public List<LoanLine> Lines { get; } = [];

    // Calendar days past the due date in the institution's time zone
    public int DaysLateAt(DateTimeOffset at, TimeZoneInfo zone)
    {
        return Math.Max(0, LocalDate(at, zone).DayNumber - LocalDate(ExpiresBy, zone).DayNumber);
    }

    private static DateOnly LocalDate(DateTimeOffset at, TimeZoneInfo zone)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);
    }
}
