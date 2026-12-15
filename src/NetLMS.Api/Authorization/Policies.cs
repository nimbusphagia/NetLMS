using Microsoft.AspNetCore.Authorization;
using NetLMS.Domain.Accounts;

namespace NetLMS.Api.Authorization;

// One policy per role, met by that role and every role above it
public static class Policies
{
    public const string Staff = nameof(AccountRole.Staff);
    public const string Librarian = nameof(AccountRole.Librarian);
    public const string Admin = nameof(AccountRole.Admin);
    public const string Owner = nameof(AccountRole.Owner);

    public static void AddRolePolicies(this AuthorizationOptions options)
    {
        AccountRole[] roles = Enum.GetValues<AccountRole>();
        for (int i = 0; i < roles.Length; i++)
        {
            string[] allowed = [.. roles[..(i + 1)].Select(role => role.ToString())];
            options.AddPolicy(roles[i].ToString(), policy => policy.RequireRole(allowed));
        }
    }
}
