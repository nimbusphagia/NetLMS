using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record CollectionRequest(string? Name, string? Code)
{
    public string? Name { get; } = Name?.Trim();

    public string? Code { get; } = Code.TrimToNull();
}

public sealed record CollectionResponse(long Id, long? InstitutionId, string Name, string? Code);

public static class CollectionMappings
{
    public static CollectionResponse ToResponse(this Collection collection)
    {
        return new(collection.Id, collection.InstitutionId, collection.Name, collection.Code);
    }
}

internal sealed class CollectionRequestValidator : AbstractValidator<CollectionRequest>
{
    public CollectionRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Collection title is missing").MaximumLength(255);
        RuleFor(request => request.Code).MaximumLength(255);
    }
}
