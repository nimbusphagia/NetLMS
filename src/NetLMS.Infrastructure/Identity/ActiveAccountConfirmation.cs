using Microsoft.AspNetCore.Identity;
using NetLMS.Domain.Accounts;

namespace NetLMS.Infrastructure.Identity;

// Identity's account confirmation hook, used to keep deactivated accounts from signing in
internal sealed class ActiveAccountConfirmation : IUserConfirmation<Account>
{
    public Task<bool> IsConfirmedAsync(UserManager<Account> manager, Account user)
    {
        return Task.FromResult(user.Active);
    }
}
