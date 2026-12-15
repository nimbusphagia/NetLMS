using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Organizations;

namespace NetLMS.Application.Common;

public interface IAppDbContext
{
    DbSet<Organization> Organizations { get; }

    DbSet<Institution> Institutions { get; }

    DbSet<Account> Accounts { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
