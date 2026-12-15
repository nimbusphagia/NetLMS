using NetLMS.Domain.Accounts;

namespace NetLMS.Application.Accounts;

public sealed record AccountResponse(
    long Id, string Username, string FullName, AccountRole Role, long? InstitutionId, bool Active, bool MustChangePassword);

// Demo: the app runs as the public demo, so the client hides what that mode blocks
public sealed record AccountMeResponse(
    long Id, string Username, string FullName, AccountRole Role, long OrganizationId, long? InstitutionId, bool MustChangePassword, bool Demo);

public static class AccountMappings
{
    public static AccountResponse ToResponse(this Account account)
    {
        return new(account.Id, account.UserName!, account.FullName, account.Role, account.InstitutionId, account.Active, account.MustChangePassword);
    }

    public static AccountMeResponse ToMeResponse(this Account account)
    {
        return new(account.Id, account.UserName!, account.FullName, account.Role, account.OrganizationId, account.InstitutionId, account.MustChangePassword, Demo: false);
    }
}
