using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

public sealed record StockEntryRequest(MovementReason? Reason, string? Notes, IReadOnlyList<StockEntryItemRequest>? Items)
{
    public string? Notes { get; } = Notes.TrimToNull();
}

// Without a shelf the copies go to the library's default one. Without label parts they are
// registered without labels; parts left out take their derived value.
public sealed record StockEntryItemRequest(long? BookId, int? Quantity, long? ShelfId, IReadOnlyDictionary<LabelPart, string?>? LabelParts);

public sealed record StockExitRequest(MovementReason? Reason, string? Notes, IReadOnlyList<long>? CopyIds)
{
    public string? Notes { get; } = Notes.TrimToNull();
}

public sealed record StockRecoveryRequest(string? Notes, IReadOnlyList<long>? CopyIds)
{
    public string? Notes { get; } = Notes.TrimToNull();
}

public sealed record StockTransferRequest(long? DestinationLibraryId, string? Notes, IReadOnlyList<long>? CopyIds)
{
    public string? Notes { get; } = Notes.TrimToNull();
}

public sealed record StockMovementFilter(MovementType? Type, MovementReason? Reason);

public sealed record StockEntryResponse(
    long MovementId, long LibraryId, MovementReason Reason, string? Notes, DateTimeOffset CreatedAt, IReadOnlyList<StockEntryCopyResponse> Copies);

// LabelText is what the copy should show; null while its book has no label in the library
public sealed record StockEntryCopyResponse(long CopyId, long BookId, int CopyNumber, long ShelfId, string ShelfName, string? LabelText);

public sealed record StockExitResponse(
    long MovementId, long LibraryId, MovementReason Reason, string? Notes, DateTimeOffset CreatedAt, IReadOnlyList<StockExitCopyResponse> Copies);

public sealed record StockExitCopyResponse(long CopyId, long BookId, int CopyNumber, CopyStatus Status);

public sealed record StockTransferResponse(long ExitMovementId, long EntryMovementId, long DestinationLibraryId, IReadOnlyList<TransferredCopy> Copies);

public sealed record TransferredCopy(long FromCopyId, long CopyId, long BookId, int CopyNumber);

public sealed record StockMovementSummaryResponse(
    long Id,
    long LibraryId,
    MovementType Type,
    MovementReason Reason,
    string? Notes,
    long SignedById,
    string SignedByName,
    DateTimeOffset CreatedAt,
    long CopyCount);

public sealed record StockMovementDetailResponse(
    long Id,
    long LibraryId,
    MovementType Type,
    MovementReason Reason,
    string? Notes,
    long SignedById,
    string SignedByName,
    DateTimeOffset CreatedAt,
    IReadOnlyList<StockMovementLineResponse> Copies);

public sealed record StockMovementLineResponse(
    long CopyId, long BookId, string BookTitle, int CopyNumber, long ShelfId, string ShelfName, CopyStatus CurrentStatus, CopyLabelResponse Label);

internal sealed class StockEntryRequestValidator : AbstractValidator<StockEntryRequest>
{
    public StockEntryRequestValidator()
    {
        RuleFor(request => request.Reason).NotNull().WithMessage("Reason is missing");
        RuleFor(request => request.Items)
            .NotEmpty().WithMessage("At least one item is required")
            .Must(items => items!.Count <= 50).WithMessage("A single entry can have at most 50 items");
        RuleForEach(request => request.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.BookId).NotNull().WithMessage("Book id is missing");
            item.RuleFor(i => i.Quantity)
                .NotNull().WithMessage("Quantity is missing")
                .InclusiveBetween(1, 100).WithMessage("Quantity must be between 1 and 100");
            item.RuleForEach(i => i.LabelParts!.Values).MaximumLength(50).OverridePropertyName("labelParts").When(i => i.LabelParts is not null);
        });
    }
}

internal sealed class StockExitRequestValidator : AbstractValidator<StockExitRequest>
{
    public StockExitRequestValidator()
    {
        RuleFor(request => request.Reason).NotNull().WithMessage("Reason is missing");
        RuleFor(request => request.CopyIds).CopyIds("A single exit can have at most 100 copies");
    }
}

internal sealed class StockRecoveryRequestValidator : AbstractValidator<StockRecoveryRequest>
{
    public StockRecoveryRequestValidator()
    {
        RuleFor(request => request.CopyIds).CopyIds("A single recovery can have at most 100 copies");
    }
}

internal sealed class StockTransferRequestValidator : AbstractValidator<StockTransferRequest>
{
    public StockTransferRequestValidator()
    {
        RuleFor(request => request.DestinationLibraryId).NotNull().WithMessage("Destination library is missing");
        RuleFor(request => request.CopyIds).CopyIds("A single transfer can have at most 100 copies");
    }
}
