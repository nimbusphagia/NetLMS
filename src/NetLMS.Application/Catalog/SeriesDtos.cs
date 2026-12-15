using FluentValidation;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record SeriesRequest(string? Name)
{
    public string? Name { get; } = Name?.Trim();
}

public sealed record SeriesResponse(long Id, long? InstitutionId, string Name);

public static class SeriesMappings
{
    public static SeriesResponse ToResponse(this Series series)
    {
        return new(series.Id, series.InstitutionId, series.Name);
    }
}

internal sealed class SeriesRequestValidator : AbstractValidator<SeriesRequest>
{
    public SeriesRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Series name is missing").MaximumLength(255);
    }
}
