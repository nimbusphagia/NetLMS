using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed record AuthorRequest(string? FirstName, string? LastName)
{
    public string? FirstName { get; } = FirstName?.Trim();

    public string? LastName { get; } = LastName.TrimToNull();
}

public sealed record AuthorResponse(long Id, long? InstitutionId, string FirstName, string? LastName);

public static class AuthorMappings
{
    public static AuthorResponse ToResponse(this Author author)
    {
        return new(author.Id, author.InstitutionId, author.FirstName, author.LastName);
    }
}

internal sealed class AuthorRequestValidator : AbstractValidator<AuthorRequest>
{
    public AuthorRequestValidator()
    {
        RuleFor(request => request.FirstName).NotEmpty().WithMessage("Author first name is missing").MaximumLength(255);
        RuleFor(request => request.LastName).MaximumLength(255);
    }
}
