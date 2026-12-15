using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts", table => table.HasCheckConstraint(
            "CK_Accounts_InstitutionByRole",
            "([Role] IN ('Owner', 'Admin') AND [InstitutionId] IS NULL) OR ([Role] IN ('Librarian', 'Staff') AND [InstitutionId] IS NOT NULL)"));
        builder.Property(account => account.UserName).HasMaxLength(100);
        builder.Property(account => account.FullName).HasMaxLength(255);
        builder.HasOne<Organization>().WithMany().HasForeignKey(account => account.OrganizationId);
        // Through the organization too, so an account cannot point to another organization's institution
        builder.HasOne<Institution>().WithMany()
            .HasForeignKey(account => new { account.OrganizationId, account.InstitutionId })
            .HasPrincipalKey(institution => new { institution.OrganizationId, institution.Id });
        builder.HasIndex(account => account.OrganizationId, "UX_Accounts_Owner").IsUnique().HasFilter("[Role] = 'Owner'");
    }
}
