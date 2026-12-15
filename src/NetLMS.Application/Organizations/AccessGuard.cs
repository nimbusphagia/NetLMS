using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Application.Organizations;

// Resources outside the current account's scope answer 404, so another organization's ids are
// indistinguishable from ids that do not exist
public sealed class AccessGuard(IAppDbContext db, ICurrentAccount current)
{
    public async Task RequireInstitutionAsync(long institutionId, CancellationToken cancellationToken)
    {
        long organizationId = current.OrganizationId;
        long? ownInstitutionId = current.InstitutionId;
        bool reachable = await db.Institutions.AnyAsync(
            institution => institution.Id == institutionId
                && institution.OrganizationId == organizationId
                && (ownInstitutionId == null || institution.Id == ownInstitutionId),
            cancellationToken);
        if (!reachable)
        {
            throw new NotFoundException("Institution not found");
        }
    }
}
