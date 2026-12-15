using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class DeweyTagConfiguration : IEntityTypeConfiguration<DeweyTag>
{
    public void Configure(EntityTypeBuilder<DeweyTag> builder)
    {
        builder.Property(tag => tag.Code).HasMaxLength(16);
        builder.Property(tag => tag.Name).HasMaxLength(255);
        builder.Property(tag => tag.Description).HasMaxLength(255);
        builder.HasIndex(tag => tag.Code).IsUnique();
    }
}
