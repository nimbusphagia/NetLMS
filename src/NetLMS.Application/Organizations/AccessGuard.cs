using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Organizations;

namespace NetLMS.Application.Organizations;

// Resources outside the current account's scope answer 404, so another organization's ids are
// indistinguishable from ids that do not exist
public sealed class AccessGuard(IAppDbContext db, ICurrentAccount current)
{
    public async Task RequireInstitutionAsync(long institutionId, CancellationToken cancellationToken)
    {
        if (!await Reachable(db.Institutions.Where(institution => institution.Id == institutionId)).AnyAsync(cancellationToken))
        {
            throw new NotFoundException("Institution not found");
        }
    }

    public async Task RequireLibraryAsync(long libraryId, CancellationToken cancellationToken)
    {
        IQueryable<Institution> institutions = db.Libraries.Where(library => library.Id == libraryId)
            .Join(db.Institutions, library => library.InstitutionId, institution => institution.Id, (_, institution) => institution);
        if (!await Reachable(institutions).AnyAsync(cancellationToken))
        {
            throw new NotFoundException("Library not found");
        }
    }

    private IQueryable<Institution> Reachable(IQueryable<Institution> institutions)
    {
        long organizationId = current.OrganizationId;
        long? ownInstitutionId = current.InstitutionId;
        return institutions.Where(institution => institution.OrganizationId == organizationId
            && (ownInstitutionId == null || institution.Id == ownInstitutionId));
    }
}
