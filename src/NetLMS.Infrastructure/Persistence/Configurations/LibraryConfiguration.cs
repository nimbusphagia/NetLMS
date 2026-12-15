using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class LibraryConfiguration : IEntityTypeConfiguration<Library>
{
    public void Configure(EntityTypeBuilder<Library> builder)
    {
        builder.Property(library => library.Name).HasMaxLength(255);
        builder.HasOne<Institution>().WithMany().HasForeignKey(library => library.InstitutionId);
        builder.HasOne(library => library.LabelScheme).WithMany().HasForeignKey(library => library.LabelSchemeId);
        builder.HasIndex(library => new { library.InstitutionId, library.Name }).IsUnique();
    }
}
