using NetLMS.Application.Common;
using NetLMS.Domain.Organizations;

namespace NetLMS.Application.Organizations;

internal sealed class OrganizationApi(IAppDbContext db) : IOrganizationApi
{
    public async Task<long> CreateOrganizationAsync(string name, CancellationToken cancellationToken)
    {
        Organization organization = new() { Name = name };
        db.Organizations.Add(organization);
        await db.SaveChangesAsync(cancellationToken);
        return organization.Id;
    }
}
