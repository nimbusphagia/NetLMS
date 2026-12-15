using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

// The catalog's unique indexes drop EF's default IS NOT NULL filter on InstitutionId: SQL Server then
// treats a null institution as one more value, as Spring's NULLS NOT DISTINCT does, so the shared
// catalog cannot repeat itself either
internal static class CatalogEntityConfiguration
{
    public static void HasCatalogScope<T>(this EntityTypeBuilder<T> builder) where T : CatalogEntity
    {
        builder.HasOne<Organization>().WithMany().HasForeignKey(entity => entity.OrganizationId);
        // Through the organization too, so a row cannot point to another organization's institution
        builder.HasOne<Institution>().WithMany()
            .HasForeignKey(entity => new { entity.OrganizationId, entity.InstitutionId })
            .HasPrincipalKey(institution => new { institution.OrganizationId, institution.Id });
    }
}
