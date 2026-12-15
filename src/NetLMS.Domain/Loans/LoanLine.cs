using NetLMS.Domain.Accounts;
using NetLMS.Domain.Inventory;

namespace NetLMS.Domain.Loans;

public sealed class LoanLine : Entity
{
    public long LoanId { get; private set; }

    public Loan Loan { get; private set; } = null!;

    public long CopyId { get; init; }

    public Copy Copy { get; private set; } = null!;

    public DateTimeOffset? ResolvedAt { get; private set; }

    public long? ResolvedById { get; private set; }

    public Account? ResolvedBy { get; private set; }

    public LoanOutcome? Outcome { get; private set; }

    public int? DaysLate { get; private set; }

    public void Resolve(LoanOutcome outcome, DateTimeOffset at, long byId, int daysLate)
    {
        Outcome = outcome;
        ResolvedAt = at;
        ResolvedById = byId;
        DaysLate = daysLate;
    }
}
