namespace NetLMS.Domain.Accounts;

// From most to least powerful: each role can do what the ones below it can
public enum AccountRole
{
    Owner,
    Admin,
    Librarian,
    Staff,
}

public static class AccountRoleExtensions
{
    extension(AccountRole role)
    {
        // Owners and admins work across the organization; the other roles belong to one institution
        public bool IsOrganizationWide => role is AccountRole.Owner or AccountRole.Admin;
    }
}
