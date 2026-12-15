using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Application.Inventory;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

public sealed record LoanRequest(long? VisitorId, IReadOnlyList<long>? CopyIds, string? Notes)
{
    public string? Notes { get; } = Notes.TrimToNull();
}

public sealed record LoanResolutionRequest(IReadOnlyList<LineResolution>? Lines, string? Notes)
{
    public string? Notes { get; } = Notes.TrimToNull();
}

public sealed record LineResolution(long? LineId, LoanOutcome? Outcome);

// Several statuses add up; none lists them all
public sealed record LoanFilter(long? VisitorId, string? VisitorName, LoanStatus[]? Status, DateOnly? CreatedFrom, DateOnly? CreatedTo)
{
    public string? VisitorName { get; } = VisitorName.TrimToNull();
}

public sealed record LoanLineResponse(long Id, long CopyId, DateTimeOffset? ResolvedAt, LoanOutcome? Outcome);

public sealed record LoanResponse(
    long Id, long LibraryId, long VisitorId, DateTimeOffset CreatedAt, DateTimeOffset ExpiresBy, string? Notes, IReadOnlyList<LoanLineResponse> Lines);

public sealed record LoanLineDetailResponse(
    long Id,
    long CopyId,
    long BookId,
    string BookTitle,
    int Iteration,
    string? Label,
    bool Damaged,
    DateTimeOffset? ResolvedAt,
    long? ResolvedById,
    string? ResolvedByName,
    LoanOutcome? Outcome,
    int? DaysLate);

// daysLate runs until today while a copy is out, then stays at the latest return's
public sealed record LoanSummaryResponse(
    long Id,
    long LibraryId,
    long VisitorId,
    string VisitorName,
    long LoanedById,
    string LoanedByName,
    AccountRole LoanedByRole,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresBy,
    LoanStatus Status,
    int DaysLate,
    long LineCount,
    long OpenLineCount,
    string? Notes,
    IReadOnlyList<LoanLineDetailResponse> Lines);

public sealed record LoanDetailResponse(
    long Id,
    long LibraryId,
    VisitorResponse Visitor,
    long LoanedById,
    string LoanedByName,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresBy,
    LoanStatus Status,
    string? Notes,
    IReadOnlyList<LoanLineDetailResponse> Lines);

// Open leaves out the overdue ones
public sealed record LoanCountResponse(long Open, long Overdue, long Closed);

internal sealed class LoanRequestValidator : AbstractValidator<LoanRequest>
{
    public LoanRequestValidator()
    {
        RuleFor(request => request.VisitorId).NotNull().WithMessage("Visitor is missing");
        RuleFor(request => request.CopyIds).CopyIds("A single loan can have at most 100 copies");
    }
}

internal sealed class LoanResolutionRequestValidator : AbstractValidator<LoanResolutionRequest>
{
    public LoanResolutionRequestValidator()
    {
        RuleFor(request => request.Lines)
            .NotEmpty().WithMessage("At least one line is required")
            .Must(lines => lines!.Count <= 100).WithMessage("A single resolution can have at most 100 lines");
        RuleForEach(request => request.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.LineId).NotNull().WithMessage("Line id is missing");
            line.RuleFor(l => l.Outcome).NotNull().WithMessage("Outcome is missing");
        });
    }
}
