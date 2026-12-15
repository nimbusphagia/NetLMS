namespace NetLMS.Application.Accounts;

// Session claims beyond Identity's id, name and role
public static class AccountClaims
{
    public const string OrganizationId = "organization_id";
    public const string InstitutionId = "institution_id";
    public const string MustChangePassword = "must_change_password";
}
