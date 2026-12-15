using FluentValidation;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record PublisherRequest(string? Name)
{
    public string? Name { get; } = Name?.Trim();
}

public sealed record PublisherResponse(long Id, long? InstitutionId, string Name);

public static class PublisherMappings
{
    public static PublisherResponse ToResponse(this Publisher publisher)
    {
        return new(publisher.Id, publisher.InstitutionId, publisher.Name);
    }
}

internal sealed class PublisherRequestValidator : AbstractValidator<PublisherRequest>
{
    public PublisherRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Publisher name is missing").MaximumLength(255);
    }
}
