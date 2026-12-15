namespace NetLMS.Application.Accounts;

// The first owner, created on startup while no owner exists
public sealed class OwnerOptions
{
    public const string Section = "Owner";

    public string Username { get; set; } = "owner";

    public string Password { get; set; } = "";

    public string OrganizationName { get; set; } = "Main organization";
}
