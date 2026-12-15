namespace NetLMS.Domain.Loans;

public sealed class Visitor : Entity
{
    public long InstitutionId { get; init; }

    public required string Name { get; set; }

    public long RoleId { get; private set; }

    public VisitorRole Role { get; set; } = null!;

    public long? GradeId { get; private set; }

    public SchoolGrade? Grade { get; set; }

    public bool Active { get; set; } = true;
}
