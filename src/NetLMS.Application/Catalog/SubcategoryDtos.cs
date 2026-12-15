using FluentValidation;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record SubcategoryRequest(string? Name, string? Code)
{
    public string? Name { get; } = Name?.Trim();

    public string? Code { get; } = Code?.Trim();
}

public sealed record SubcategoryResponse(long Id, long? InstitutionId, string Name, string Code);

public static class SubcategoryMappings
{
    public static SubcategoryResponse ToResponse(this Subcategory subcategory)
    {
        return new(subcategory.Id, subcategory.InstitutionId, subcategory.Name, subcategory.Code);
    }
}

internal sealed class SubcategoryRequestValidator : AbstractValidator<SubcategoryRequest>
{
    public SubcategoryRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Subcategory name is missing").MaximumLength(255);
        RuleFor(request => request.Code).NotEmpty().WithMessage("Subcategory code is missing").MaximumLength(255);
    }
}
