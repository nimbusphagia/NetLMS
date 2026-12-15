using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Loans;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class SchoolGradeConfiguration : IEntityTypeConfiguration<SchoolGrade>
{
    public void Configure(EntityTypeBuilder<SchoolGrade> builder)
    {
        builder.ToTable("SchoolGrades", table => table.HasCheckConstraint(
            "CK_SchoolGrades_Grade",
            "([Level] = 'Primary' AND [Grade] BETWEEN 1 AND 6) OR ([Level] = 'Secondary' AND [Grade] BETWEEN 1 AND 5)"));
        builder.HasOne<Organization>().WithMany().HasForeignKey(grade => grade.OrganizationId);
        builder.HasOne<Institution>().WithMany()
            .HasForeignKey(grade => new { grade.OrganizationId, grade.InstitutionId })
            .HasPrincipalKey(institution => new { institution.OrganizationId, institution.Id });
        builder.HasIndex(grade => new { grade.OrganizationId, grade.InstitutionId, grade.Level, grade.Grade }).IsUnique().HasFilter(null);
    }
}
