using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Loans;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans", table => table.HasCheckConstraint("CK_Loans_ExpiresBy", "[ExpiresBy] > [CreatedAt]"));
        builder.HasOne(loan => loan.Library).WithMany().HasForeignKey(loan => loan.LibraryId);
        builder.HasOne(loan => loan.LoanedBy).WithMany().HasForeignKey(loan => loan.LoanedById);
        builder.HasOne(loan => loan.LoanedTo).WithMany().HasForeignKey(loan => loan.LoanedToId);
        builder.HasMany(loan => loan.Lines).WithOne(line => line.Loan).HasForeignKey(line => line.LoanId);
        builder.HasIndex(loan => new { loan.LibraryId, loan.CreatedAt });
    }
}
