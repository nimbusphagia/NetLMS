using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class MalagaEntryConfiguration : IEntityTypeConfiguration<MalagaEntry>
{
    public void Configure(EntityTypeBuilder<MalagaEntry> builder)
    {
        builder.ToTable("MalagaEntries");
        builder.Property(entry => entry.Letter).HasMaxLength(2);
        builder.Property(entry => entry.Entry).HasMaxLength(255);
        builder.Property(entry => entry.Qualifier).HasMaxLength(255);
        builder.HasIndex(entry => entry.Letter);
    }
}
