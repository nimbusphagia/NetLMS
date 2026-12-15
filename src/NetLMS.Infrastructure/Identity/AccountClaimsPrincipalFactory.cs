using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NetLMS.Application.Accounts;
using NetLMS.Domain.Accounts;

namespace NetLMS.Infrastructure.Identity;

// Rebuilt from the account on every request, since the security stamp is checked on every request
internal sealed class AccountClaimsPrincipalFactory(UserManager<Account> users, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<Account>(users, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Account account)
    {
        ClaimsIdentity identity = await base.GenerateClaimsAsync(account);
        identity.AddClaim(new(Options.ClaimsIdentity.RoleClaimType, account.Role.ToString()));
        identity.AddClaim(new(AccountClaims.OrganizationId, account.OrganizationId.ToString(CultureInfo.InvariantCulture)));
        if (account.InstitutionId is long institutionId)
        {
            identity.AddClaim(new(AccountClaims.InstitutionId, institutionId.ToString(CultureInfo.InvariantCulture)));
        }
        if (account.MustChangePassword)
        {
            identity.AddClaim(new(AccountClaims.MustChangePassword, "true"));
        }
        return identity;
    }
}
