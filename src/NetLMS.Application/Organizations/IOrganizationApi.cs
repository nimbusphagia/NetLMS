namespace NetLMS.Application.Organizations;

// What other modules may change in this one
public interface IOrganizationApi
{
    Task<long> CreateOrganizationAsync(string name, CancellationToken cancellationToken);
}
