using NetLMS.Domain.Inventory;

namespace NetLMS.Domain.Loans;

// Read from the VisitorOpenLoansByLibrary function: copies out in one library. Overdue ones are past
// their due date, blocking ones past the role's grace days too, which is what stops new loans.
public sealed class VisitorOpenLoans
{
    public long VisitorId { get; init; }

    public long InstitutionId { get; init; }

    public long LibraryId { get; init; }

    public Library Library { get; init; } = null!;

    public long Open { get; init; }

    public long Overdue { get; init; }

    public long Blocking { get; init; }
}
