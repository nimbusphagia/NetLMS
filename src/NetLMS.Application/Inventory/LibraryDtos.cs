using FluentValidation;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// The label scheme is read only on creation, where it defaults to the Spring template
public sealed record LibraryRequest(string? Name, long? LabelSchemeId)
{
    public string? Name { get; } = Name?.Trim();
}

public sealed record LibraryResponse(long Id, long InstitutionId, string Name, bool Active, long LabelSchemeId);

public static class LibraryMappings
{
    public static LibraryResponse ToResponse(this Library library)
    {
        return new(library.Id, library.InstitutionId, library.Name, library.Active, library.LabelSchemeId);
    }
}

internal sealed class LibraryRequestValidator : AbstractValidator<LibraryRequest>
{
    public LibraryRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Library name is missing").MaximumLength(255);
    }
}
