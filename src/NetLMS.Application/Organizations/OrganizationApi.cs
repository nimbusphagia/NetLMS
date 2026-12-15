using NetLMS.Application.Common;
using NetLMS.Application.Loans;
using NetLMS.Domain.Organizations;

namespace NetLMS.Application.Organizations;

internal sealed class OrganizationApi(IAppDbContext db, ILoanApi loans) : IOrganizationApi
{
    public async Task<long> CreateOrganizationAsync(string name, CancellationToken cancellationToken)
    {
        Organization organization = new() { Name = name };
        db.Organizations.Add(organization);
        await db.SaveChangesAsync(cancellationToken);
        await loans.CreateTemplatesAsync(organization.Id, cancellationToken);
        return organization.Id;
    }
}
