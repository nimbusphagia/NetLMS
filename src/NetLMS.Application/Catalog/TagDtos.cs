using FluentValidation;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record TagRequest(string? Name)
{
    public string? Name { get; } = Name?.Trim();
}

public sealed record TagResponse(long Id, long? InstitutionId, string Name);

public static class TagMappings
{
    public static TagResponse ToResponse(this Tag tag)
    {
        return new(tag.Id, tag.InstitutionId, tag.Name);
    }
}

internal sealed class TagRequestValidator : AbstractValidator<TagRequest>
{
    public TagRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Tag name is missing").MaximumLength(255);
    }
}
