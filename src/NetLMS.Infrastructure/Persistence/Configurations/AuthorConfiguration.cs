using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class AuthorConfiguration : IEntityTypeConfiguration<Author>
{
    public void Configure(EntityTypeBuilder<Author> builder)
    {
        builder.HasCatalogScope();
        builder.Property(author => author.FirstName).HasMaxLength(255);
        builder.Property(author => author.LastName).HasMaxLength(255);
        builder.HasIndex(author => new { author.OrganizationId, author.InstitutionId, author.FirstName, author.LastName }).IsUnique().HasFilter(null);
    }
}
