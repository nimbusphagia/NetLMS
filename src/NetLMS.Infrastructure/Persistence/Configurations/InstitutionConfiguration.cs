using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class InstitutionConfiguration : IEntityTypeConfiguration<Institution>
{
    public void Configure(EntityTypeBuilder<Institution> builder)
    {
        builder.Property(institution => institution.Name).HasMaxLength(255);
        builder.Property(institution => institution.TimeZone).HasMaxLength(64);
        builder.HasOne<Organization>().WithMany().HasForeignKey(institution => institution.OrganizationId);
        builder.HasIndex(institution => new { institution.OrganizationId, institution.Name }).IsUnique();
    }
}
