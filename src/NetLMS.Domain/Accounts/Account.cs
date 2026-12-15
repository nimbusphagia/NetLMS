using Microsoft.AspNetCore.Identity;

namespace NetLMS.Domain.Accounts;

// Identity's ConcurrencyStamp stands in for the RowVersion of the other entities
public sealed class Account : IdentityUser<long>
{
    public long OrganizationId { get; set; }

    public long? InstitutionId { get; set; }

    public required string FullName { get; set; }

    public AccountRole Role { get; set; }

    public bool Active { get; set; } = true;

    // Set for seeded and reset passwords, which the account must replace before doing anything else
    public bool MustChangePassword { get; set; }
}
