using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Loans;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class VisitorIncidentTypeConfiguration : IEntityTypeConfiguration<VisitorIncidentType>
{
    public void Configure(EntityTypeBuilder<VisitorIncidentType> builder)
    {
        builder.ToTable("VisitorIncidentTypes", table => table.HasCheckConstraint("CK_VisitorIncidentTypes_Weight", "[Weight] > 0"));
        builder.Property(type => type.Name).HasMaxLength(255);
        builder.HasOne<Institution>().WithMany().HasForeignKey(type => type.InstitutionId);
        builder.HasAlternateKey(type => new { type.InstitutionId, type.Id });
        builder.HasIndex(type => new { type.InstitutionId, type.Name }).IsUnique();
    }
}
