namespace NetLMS.Domain.Loans;

// Overdue once past the due date while a copy is still out
public enum LoanStatus
{
    Open,
    Overdue,
    Closed,
}
