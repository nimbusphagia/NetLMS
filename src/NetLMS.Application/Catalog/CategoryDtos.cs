using FluentValidation;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record CategoryRequest(string? Name, string? Code)
{
    public string? Name { get; } = Name?.Trim();

    public string? Code { get; } = Code?.Trim();
}

public sealed record CategoryResponse(long Id, long? InstitutionId, string Name, string Code);

public static class CategoryMappings
{
    public static CategoryResponse ToResponse(this Category category)
    {
        return new(category.Id, category.InstitutionId, category.Name, category.Code);
    }
}

internal sealed class CategoryRequestValidator : AbstractValidator<CategoryRequest>
{
    public CategoryRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Category name is missing").MaximumLength(255);
        RuleFor(request => request.Code).NotEmpty().WithMessage("Category code is missing").MaximumLength(255);
    }
}
