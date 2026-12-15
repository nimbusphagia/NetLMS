using FluentValidation;
using NetLMS.Domain.Organizations;

namespace NetLMS.Application.Organizations;

public sealed record InstitutionRequest(string? Name, string? TimeZone);

public sealed record InstitutionResponse(long Id, string Name, string TimeZone, bool Active);

public static class InstitutionMappings
{
    public static InstitutionResponse ToResponse(this Institution institution)
    {
        return new(institution.Id, institution.Name, institution.TimeZone, institution.Active);
    }
}

internal sealed class InstitutionRequestValidator : AbstractValidator<InstitutionRequest>
{
    public InstitutionRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Institution name is missing").MaximumLength(255);
        RuleFor(request => request.TimeZone).NotEmpty().WithMessage("Time zone is missing").MaximumLength(64);
    }
}
