using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

public sealed record ShelfRequest(string? Name, string? Description)
{
    public string? Name { get; } = Name?.Trim();

    public string? Description { get; } = Description.TrimToNull();
}

// Q matches the title or the stuck label; without a status, the copies on the shelf
public sealed record ShelfCopyFilter(string? Q, bool? Damaged, CopyStatus[]? Status)
{
    public string? Q { get; } = Q.TrimToNull();
}

// Copies counts the ones on the shelf: available or on loan
public sealed record ShelfResponse(long Id, long LibraryId, string Name, string? Description, bool DefaultShelf, CopyCount Copies);

public static class ShelfMappings
{
    public static ShelfResponse ToResponse(this Shelf shelf, CopyCount copies)
    {
        return new(shelf.Id, shelf.LibraryId, shelf.Name, shelf.Description, shelf.IsDefault, copies);
    }
}

internal sealed class ShelfRequestValidator : AbstractValidator<ShelfRequest>
{
    public ShelfRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Shelf name is missing").MaximumLength(255);
        RuleFor(request => request.Description).MaximumLength(255);
    }
}
