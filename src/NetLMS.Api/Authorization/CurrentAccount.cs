using System.Globalization;
using System.Security.Claims;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Accounts;

namespace NetLMS.Api.Authorization;

internal sealed class CurrentAccount(IHttpContextAccessor accessor) : ICurrentAccount
{
    private ClaimsPrincipal User => accessor.HttpContext?.User is { Identity.IsAuthenticated: true } user
        ? user
        : throw new UnauthorizedException("Not authenticated");

    public long Id => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);

    public long OrganizationId => long.Parse(User.FindFirstValue(AccountClaims.OrganizationId)!, CultureInfo.InvariantCulture);

    public long? InstitutionId => User.FindFirstValue(AccountClaims.InstitutionId) is string id ? long.Parse(id, CultureInfo.InvariantCulture) : null;

    public AccountRole Role => Enum.Parse<AccountRole>(User.FindFirstValue(ClaimTypes.Role)!);
}
