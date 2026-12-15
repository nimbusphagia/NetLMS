using FluentValidation;
using NetLMS.Domain.Loans;

namespace NetLMS.Application.Loans;

public sealed record VisitorRoleRequest(string? Name, bool RequiresGrade, int? MaxDays, int? MaxActiveLoans, int? OverdueBlockThreshold, int? GraceDays)
{
    public string? Name { get; } = Name?.Trim();

    public void ApplyTo(VisitorRole role)
    {
        role.Name = Name!;
        role.RequiresGrade = RequiresGrade;
        role.MaxDays = MaxDays!.Value;
        role.MaxActiveLoans = MaxActiveLoans!.Value;
        role.OverdueBlockThreshold = OverdueBlockThreshold!.Value;
        role.GraceDays = GraceDays!.Value;
    }
}

public sealed record VisitorRoleResponse(long Id, string Name, bool RequiresGrade, int MaxDays, int MaxActiveLoans, int OverdueBlockThreshold, int GraceDays);

public sealed record SchoolGradeRequest(GradeLevel? Level, int? Grade);

public sealed record SchoolGradeResponse(long Id, GradeLevel Level, int Grade);

public static class VisitorRuleMappings
{
    public static VisitorRoleResponse ToResponse(this VisitorRole role)
    {
        return new(role.Id, role.Name, role.RequiresGrade, role.MaxDays, role.MaxActiveLoans, role.OverdueBlockThreshold, role.GraceDays);
    }

    public static SchoolGradeResponse ToResponse(this SchoolGrade grade)
    {
        return new(grade.Id, grade.Level, grade.Grade);
    }
}

internal sealed class VisitorRoleRequestValidator : AbstractValidator<VisitorRoleRequest>
{
    public VisitorRoleRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().WithMessage("Role name is missing").MaximumLength(255);
        RuleFor(request => request.MaxDays).NotNull().WithMessage("Maximum days is missing").GreaterThan(0);
        RuleFor(request => request.MaxActiveLoans).NotNull().WithMessage("Maximum active loans is missing").GreaterThan(0);
        RuleFor(request => request.OverdueBlockThreshold).NotNull().WithMessage("Overdue block threshold is missing").GreaterThan(0);
        RuleFor(request => request.GraceDays).NotNull().WithMessage("Grace days is missing").GreaterThanOrEqualTo(0);
    }
}

internal sealed class SchoolGradeRequestValidator : AbstractValidator<SchoolGradeRequest>
{
    public SchoolGradeRequestValidator()
    {
        RuleFor(request => request.Level).NotNull().WithMessage("Level is missing");
        RuleFor(request => request.Grade).NotNull().WithMessage("Grade is missing").GreaterThan(0);
    }
}
