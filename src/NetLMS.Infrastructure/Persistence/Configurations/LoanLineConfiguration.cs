using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Loans;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class LoanLineConfiguration : IEntityTypeConfiguration<LoanLine>
{
    public void Configure(EntityTypeBuilder<LoanLine> builder)
    {
        builder.ToTable("LoanLines", table =>
        {
            table.HasCheckConstraint("CK_LoanLines_DaysLate", "[DaysLate] >= 0");
            table.HasCheckConstraint(
                "CK_LoanLines_Resolution",
                "([ResolvedAt] IS NULL AND [ResolvedById] IS NULL AND [Outcome] IS NULL AND [DaysLate] IS NULL)"
                + " OR ([ResolvedAt] IS NOT NULL AND [ResolvedById] IS NOT NULL AND [Outcome] IS NOT NULL AND [DaysLate] IS NOT NULL)");
        });
        builder.HasOne(line => line.Copy).WithMany().HasForeignKey(line => line.CopyId);
        builder.HasOne(line => line.ResolvedBy).WithMany().HasForeignKey(line => line.ResolvedById);
        builder.HasIndex(line => new { line.LoanId, line.CopyId }).IsUnique();
        // A copy is out on one loan at a time
        builder.HasIndex(line => line.CopyId, "UX_LoanLines_OpenCopy").IsUnique().HasFilter("[ResolvedAt] IS NULL");
    }
}
