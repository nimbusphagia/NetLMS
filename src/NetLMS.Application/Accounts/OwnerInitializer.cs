using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NetLMS.Application.Common;
using NetLMS.Domain.Accounts;

namespace NetLMS.Application.Accounts;

public sealed class OwnerInitializer(IAppDbContext db, AccountService accounts, IOptions<OwnerOptions> options)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (await db.Accounts.AnyAsync(account => account.Role == AccountRole.Owner, cancellationToken))
        {
            return;
        }
        OwnerOptions owner = options.Value;
        if (string.IsNullOrWhiteSpace(owner.Password))
        {
            throw new InvalidOperationException($"No owner account exists and {OwnerOptions.Section}:Password is not set");
        }
        Account account = new() { UserName = owner.Username, FullName = "Owner", Role = AccountRole.Owner, MustChangePassword = true };
        await accounts.CreateOwnerAsync(owner.OrganizationName, account, owner.Password, cancellationToken);
    }
}
