using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Loans;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class VisitorConfiguration : IEntityTypeConfiguration<Visitor>
{
    public void Configure(EntityTypeBuilder<Visitor> builder)
    {
        builder.Property(visitor => visitor.Name).HasMaxLength(255);
        builder.HasOne<Institution>().WithMany().HasForeignKey(visitor => visitor.InstitutionId);
        builder.HasOne(visitor => visitor.Role).WithMany().HasForeignKey(visitor => visitor.RoleId);
        builder.HasOne(visitor => visitor.Grade).WithMany().HasForeignKey(visitor => visitor.GradeId);
        builder.HasAlternateKey(visitor => new { visitor.InstitutionId, visitor.Id });
        // Active students of a grade, or visitors without one, tell each other apart by name
        builder.HasIndex(visitor => new { visitor.InstitutionId, visitor.GradeId, visitor.Name }, "UX_Visitors_Name")
            .IsUnique()
            .HasFilter("[Active] = 1");
    }
}
