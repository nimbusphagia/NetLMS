using FluentValidation;
using NetLMS.Application.Common;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

public sealed record VisitorRequest(string? Name, long? RoleId, long? GradeId)
{
    public string? Name { get; } = Name?.Trim();
}

// Active visitors only unless asked otherwise
public sealed record VisitorFilter(string? Search, long? RoleId, long? GradeId, bool? Active)
{
    public string? Search { get; } = Search.TrimToNull();

    public bool? Active { get; } = Active ?? true;
}

public sealed record VisitorResponse(long Id, string Name, VisitorRoleResponse Role, SchoolGradeResponse? Grade, bool Active);

public static class VisitorMappings
{
    public static VisitorResponse ToResponse(this Visitor visitor)
    {
        return new(visitor.Id, visitor.Name, visitor.Role.ToResponse(), visitor.Grade?.ToResponse(), visitor.Active);
    }
}

internal sealed class VisitorRequestValidator : AbstractValidator<VisitorRequest>
{
    public VisitorRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Visitor name is missing").MaximumLength(255);
        RuleFor(request => request.RoleId).NotNull().WithMessage("Visitor role is missing");
    }
}
