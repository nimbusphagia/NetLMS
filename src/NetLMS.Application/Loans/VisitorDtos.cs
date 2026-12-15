using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

public sealed record VisitorRequest(string? Name, long? RoleId, long? GradeId)
{
    public string? Name { get; } = Name?.Trim();
}

// Active visitors only unless asked otherwise. Several reputations add up; incidents count over the
// reputation's 12 months.
public sealed record VisitorFilter(
    string? Search, long? RoleId, long? GradeId, bool? Active, Reputation[]? Reputation, bool? HasIncidents, bool? HasOverdueLoans)
{
    public string? Search { get; } = Search.TrimToNull();

    public bool? Active { get; } = Active ?? true;
}

// loanedCopies counts the copies ever lent to them in the library the listing asked about, and is
// null when it asked about none
public sealed record VisitorResponse(
    long Id, string Name, VisitorRoleResponse Role, SchoolGradeResponse? Grade, bool Active, Reputation Reputation, long? LoanedCopies);

// Reputation and loans span the institution's libraries, broken down by library
public sealed record VisitorDetailResponse(
    long Id,
    string Name,
    VisitorRoleResponse Role,
    SchoolGradeResponse? Grade,
    bool Active,
    Reputation Reputation,
    IReadOnlyList<ReputationHistoryResponse> ReputationBreakdown,
    IReadOnlyList<OpenLoansResponse> OpenLoans);

// A null library holds the incidents recorded for the whole institution
public sealed record ReputationHistoryResponse(LibraryRef? Library, long Resolved, long Late, long Damaged, long Lost, long IncidentPoints);

// Overdue copies are past their due date; blocking ones are past the role's grace days too, which is
// what the loan block counts
public sealed record OpenLoansResponse(LibraryRef Library, long Open, long Overdue, long Blocking);

public sealed record VisitorCountResponse(long Total, IReadOnlyDictionary<Reputation, long> Reputation, long WithIncidents, long WithOverdueLoans);

public static class VisitorMappings
{
    public static VisitorResponse ToResponse(this Visitor visitor, Reputation reputation, long? loanedCopies = null)
    {
        return new(visitor.Id, visitor.Name, visitor.Role.ToResponse(), visitor.Grade?.ToResponse(), visitor.Active, reputation, loanedCopies);
    }
}

internal sealed class VisitorRequestValidator : AbstractValidator<VisitorRequest>
{
    public VisitorRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Visitor name is missing").MaximumLength(255);
        RuleFor(request => request.RoleId).NotNull().WithMessage("Visitor role is missing");
    }
}
