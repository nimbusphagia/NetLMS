using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Loans;

namespace NetLMS.Infrastructure.Persistence.Configurations;

// Rows of the table-valued functions in the Loans migration, which have no table of their own
internal sealed class VisitorStatsConfiguration
    : IEntityTypeConfiguration<VisitorStats>, IEntityTypeConfiguration<VisitorLibraryHistory>, IEntityTypeConfiguration<VisitorOpenLoans>
{
    public void Configure(EntityTypeBuilder<VisitorStats> builder)
    {
        builder.HasNoKey().ToTable((string?)null);
    }

    public void Configure(EntityTypeBuilder<VisitorLibraryHistory> builder)
    {
        builder.HasNoKey().ToTable((string?)null);
        builder.HasOne(history => history.Library).WithMany().HasForeignKey(history => history.LibraryId);
    }

    public void Configure(EntityTypeBuilder<VisitorOpenLoans> builder)
    {
        builder.HasNoKey().ToTable((string?)null);
        builder.HasOne(open => open.Library).WithMany().HasForeignKey(open => open.LibraryId);
    }
}
