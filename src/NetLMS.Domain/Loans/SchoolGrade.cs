namespace NetLMS.Domain.Loans;

// A null institution is the organization's template, copied into each new institution
public sealed class SchoolGrade : Entity
{
    public long OrganizationId { get; init; }

    public long? InstitutionId { get; init; }

    public GradeLevel Level { get; init; }

    public int Grade { get; init; }
}
