using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class LabelSchemeConfiguration : IEntityTypeConfiguration<LabelScheme>
{
    public void Configure(EntityTypeBuilder<LabelScheme> builder)
    {
        builder.Property(scheme => scheme.Name).HasMaxLength(255);
        builder.Property(scheme => scheme.Layout).IsJson();
        builder.HasOne<Organization>().WithMany().HasForeignKey(scheme => scheme.OrganizationId);
        // Without the default IS NOT NULL filter, so templates cannot repeat a name either
        builder.HasIndex(scheme => new { scheme.OrganizationId, scheme.Name }).IsUnique().HasFilter(null);

        // The system needs both templates to work, so they come with the schema and not with a seed
        DateTimeOffset created = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
        builder.HasData(
            new { Id = 1L, Name = LabelScheme.DefaultTemplate, Layout = Spring, CreatedAt = created, UpdatedAt = created },
            new { Id = 2L, Name = "Native", Layout = Native, CreatedAt = created, UpdatedAt = created });
    }

    private static LabelLayout Spring => new([
        new(null, [new(LabelPart.Category, false, true)]),
        new(null, [new(LabelPart.Dewey, false, true)]),
        new(null, [new(LabelPart.AuthorMalaga, false, true)]),
        new(null, [new(LabelPart.Title, true, true)]),
        new(null, [new(LabelPart.CollectionVolume, false, false, "v.")]),
        new(null, [new(LabelPart.SeriesVolume, false, false, "t.")]),
        new(null, [new(LabelPart.CopyNumber, true, false, "c.")]),
    ]);

    private static LabelLayout Native => new([
        new("-", [
            new(LabelPart.Category, true, false),
            new(LabelPart.AuthorLetters, true, false),
            new(LabelPart.Subcategory, true, false),
            new(LabelPart.Title, true, false),
            new(LabelPart.CopyNumber, true, false),
        ]),
    ]);
}
