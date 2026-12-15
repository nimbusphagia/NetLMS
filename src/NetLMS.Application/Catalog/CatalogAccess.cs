using NetLMS.Application.Accounts;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

// A null institution id is the shared catalog: the whole organization reads it and only admins write
// it. An institution's exclusive rows may use shared rows, never the other way around. Routes under
// an institution were already checked against the account.
public sealed class CatalogAccess(ICurrentAccount current)
{
    public long OrganizationId => current.OrganizationId;

    public bool IsAdmin => current.Role.IsOrganizationWide;

    public void RequireWriter(long? institutionId)
    {
        if (institutionId is null && !IsAdmin)
        {
            throw new ForbiddenException(ErrorCodes.RequiresAdmin, "Only an admin can change the shared catalog");
        }
    }

    // Shared routes have no exclusive part, whatever the requested scope
    public IQueryable<T> In<T>(IQueryable<T> rows, long? institutionId, CatalogScope scope) where T : CatalogEntity
    {
        long organizationId = current.OrganizationId;
        rows = rows.Where(row => row.OrganizationId == organizationId);
        return (institutionId is null ? CatalogScope.Shared : scope) switch
        {
            CatalogScope.Shared => rows.Where(row => row.InstitutionId == null),
            CatalogScope.Exclusive => rows.Where(row => row.InstitutionId == institutionId),
            _ => rows.Where(row => row.InstitutionId == null || row.InstitutionId == institutionId),
        };
    }

    // The rows this scope can read or reference: shared, or exclusive to the same institution
    public IQueryable<T> Visible<T>(IQueryable<T> rows, long? institutionId) where T : CatalogEntity
    {
        return In(rows, institutionId, CatalogScope.All);
    }

    // The rows that live in exactly this scope, the only ones its routes may change
    public IQueryable<T> Owned<T>(IQueryable<T> rows, long? institutionId) where T : CatalogEntity
    {
        return In(rows, institutionId, CatalogScope.Exclusive);
    }
}
