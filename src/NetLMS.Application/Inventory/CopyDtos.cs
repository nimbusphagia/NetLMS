using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// Status takes any of several; without one, the copies still in the inventory, like a shelf's.
// LabelState takes any of several too; without one, any state. Q matches the title or the stuck
// label, like a shelf's.
public sealed record CopyFilter(long? BookId, long? ShelfId, CopyStatus[]? Status, LabelState[]? LabelState, string? Q)
{
    public string? Q { get; } = Q.TrimToNull();
}

public sealed record CopyMoveRequest(long? ShelfId, IReadOnlyList<long>? CopyIds);

public sealed record CopyConditionRequest(string? Reason)
{
    public string? Reason { get; } = Reason?.Trim();
}

public sealed record CopyResponse(
    long Id,
    long LibraryId,
    long BookId,
    string BookTitle,
    string? Isbn,
    int CopyNumber,
    long ShelfId,
    string ShelfName,
    CopyStatus Status,
    DateTimeOffset? DamagedAt,
    CopyLabelResponse Label);

public sealed record CopyConditionEventResponse(
    long Id, CopyConditionEventType Type, string? Reason, long ActorId, string ActorName, DateTimeOffset CreatedAt);

public static class CopyMappings
{
    // Needs the copy's book and shelf loaded
    public static CopyResponse ToResponse(this Copy copy, CopyLabelResponse label)
    {
        return new(copy.Id, copy.LibraryId, copy.BookId, copy.Book.Title, copy.Book.Isbn, copy.Iteration, copy.ShelfId, copy.Shelf.Name, copy.Status, copy.DamagedAt, label);
    }

    internal static IQueryable<Copy> WithDetail(this IQueryable<Copy> copies)
    {
        return copies.Include(copy => copy.Book).Include(copy => copy.Shelf);
    }

    internal static IQueryable<Copy> WithStatus(this IQueryable<Copy> copies, CopyStatus[]? statuses)
    {
        return statuses is { Length: > 0 } ? copies.Where(copy => statuses.Contains(copy.Status)) : copies.OnShelves();
    }
}

internal sealed class CopyMoveRequestValidator : AbstractValidator<CopyMoveRequest>
{
    public CopyMoveRequestValidator()
    {
        RuleFor(request => request.ShelfId).NotNull().WithMessage("Shelf id is missing");
        RuleFor(request => request.CopyIds).CopyIds("At most 100 copies can be moved at once");
    }
}

internal sealed class CopyConditionRequestValidator : AbstractValidator<CopyConditionRequest>
{
    public CopyConditionRequestValidator()
    {
        RuleFor(request => request.Reason).NotEmpty().WithMessage("Reason is missing");
    }
}

internal static class CopyIdsRule
{
    public static void CopyIds<T>(this IRuleBuilder<T, IReadOnlyList<long>?> rule, string tooMany)
    {
        rule.NotEmpty().WithMessage("At least one copy is required").Must(ids => ids!.Count <= 100).WithMessage(tooMany);
    }
}
