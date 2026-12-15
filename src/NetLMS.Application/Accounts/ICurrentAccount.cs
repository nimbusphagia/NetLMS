using NetLMS.Domain.Accounts;

namespace NetLMS.Application.Accounts;

// The signed-in account, as its session claims describe it
public interface ICurrentAccount
{
    long Id { get; }

    long OrganizationId { get; }

    // Null for organization-wide roles
    long? InstitutionId { get; }

    AccountRole Role { get; }
}
