namespace NetLMS.Application.Loans;

// What other modules may change in this one
public interface ILoanApi
{
    // The visitor roles and school grades every new organization starts with
    Task CreateTemplatesAsync(long organizationId, CancellationToken cancellationToken);

    Task CopyTemplatesAsync(long organizationId, long institutionId, CancellationToken cancellationToken);
}
