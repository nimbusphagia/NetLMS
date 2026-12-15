using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Loans;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class VisitorRoleConfiguration : IEntityTypeConfiguration<VisitorRole>
{
    public void Configure(EntityTypeBuilder<VisitorRole> builder)
    {
        builder.ToTable("VisitorRoles", table =>
        {
            table.HasCheckConstraint("CK_VisitorRoles_MaxDays", "[MaxDays] > 0");
            table.HasCheckConstraint("CK_VisitorRoles_MaxActiveLoans", "[MaxActiveLoans] > 0");
            table.HasCheckConstraint("CK_VisitorRoles_OverdueBlockThreshold", "[OverdueBlockThreshold] > 0");
            table.HasCheckConstraint("CK_VisitorRoles_GraceDays", "[GraceDays] >= 0");
        });
        builder.Property(role => role.Name).HasMaxLength(255);
        builder.HasOne<Organization>().WithMany().HasForeignKey(role => role.OrganizationId);
        builder.HasOne<Institution>().WithMany()
            .HasForeignKey(role => new { role.OrganizationId, role.InstitutionId })
            .HasPrincipalKey(institution => new { institution.OrganizationId, institution.Id });
        // Without EF's IS NOT NULL filter, so the templates cannot repeat a name either
        builder.HasIndex(role => new { role.OrganizationId, role.InstitutionId, role.Name }).IsUnique().HasFilter(null);
    }
}
