using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Organizations;
using NetLMS.Domain.Accounts;

namespace NetLMS.Application.Accounts;

// Changing the security stamp closes the account's open sessions, which check it on every request
public sealed class AccountService(
    IAppDbContext db, UserManager<Account> users, ICurrentAccount current, AccessGuard guard, IOrganizationApi organizations)
{
    private static readonly SortFields<Account> Sort = new SortFields<Account>()
        .Add("username", account => account.UserName)
        .Add("fullName", account => account.FullName)
        .Add("role", account => account.Role);

    public Task<PagedResponse<AccountResponse>> FindAllAsync(
        long? institutionId, AccountRole? role, bool? active, PageRequest page, CancellationToken cancellationToken)
    {
        long organizationId = current.OrganizationId;
        // Client accounts only see their own institution
        institutionId = current.InstitutionId ?? institutionId;
        return db.Accounts
            .Where(account => account.OrganizationId == organizationId)
            .Where(account => institutionId == null || account.InstitutionId == institutionId)
            .Where(account => role == null || account.Role == role)
            .Where(account => active == null || account.Active == active)
            .SortBy(page, Sort, "username")
            .Select(account => account.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<AccountResponse> FindOneAsync(long id, CancellationToken cancellationToken)
    {
        return (await FindVisibleAsync(id, cancellationToken)).ToResponse();
    }

    public async Task<AccountMeResponse> FindMeAsync(CancellationToken cancellationToken)
    {
        return (await FindCurrentAsync(cancellationToken)).ToMeResponse();
    }

    public async Task<AccountResponse> CreateAsync(AccountCreateRequest request, CancellationToken cancellationToken)
    {
        await RequireCanManageAsync(request.Role!.Value, request.InstitutionId, cancellationToken);
        Account account = new()
        {
            OrganizationId = current.OrganizationId,
            InstitutionId = request.InstitutionId,
            UserName = request.Username!.Trim(),
            FullName = request.FullName!.Trim(),
            Role = request.Role.Value,
            MustChangePassword = true,
        };
        Ensure(await users.CreateAsync(account, request.Password!));
        return account.ToResponse();
    }

    public async Task<AccountResponse> EditAsync(long id, AccountUpdateRequest request, CancellationToken cancellationToken)
    {
        Account account = await FindManageableAsync(id, cancellationToken);
        await RequireCanManageAsync(request.Role!.Value, request.InstitutionId, cancellationToken);
        bool scopeChanged = account.Role != request.Role || account.InstitutionId != request.InstitutionId;
        account.FullName = request.FullName!.Trim();
        account.Role = request.Role.Value;
        account.InstitutionId = request.InstitutionId;
        // Signed out, the account comes back to a client that loads its new scope
        Ensure(scopeChanged ? await users.UpdateSecurityStampAsync(account) : await users.UpdateAsync(account));
        return account.ToResponse();
    }

    public async Task<AccountResponse> SetActiveAsync(long id, bool active, CancellationToken cancellationToken)
    {
        Account account = await FindManageableAsync(id, cancellationToken);
        account.Active = active;
        Ensure(active ? await users.UpdateAsync(account) : await users.UpdateSecurityStampAsync(account));
        return account.ToResponse();
    }

    public async Task<AccountResponse> ResetPasswordAsync(long id, PasswordResetRequest request, CancellationToken cancellationToken)
    {
        Account account = await FindManageableAsync(id, cancellationToken);
        account.PasswordHash = users.PasswordHasher.HashPassword(account, request.NewPassword!);
        account.MustChangePassword = true;
        Ensure(await users.UpdateSecurityStampAsync(account));
        return account.ToResponse();
    }

    // Closes the other sessions, which may belong to whoever learnt the old password; the caller
    // signs the current one in again
    public async Task<Account> ChangeOwnPasswordAsync(PasswordChangeRequest request, CancellationToken cancellationToken)
    {
        Account account = await FindCurrentAsync(cancellationToken);
        if (!await users.CheckPasswordAsync(account, request.CurrentPassword!))
        {
            throw new BadRequestException("Current password is incorrect");
        }
        if (await users.CheckPasswordAsync(account, request.NewPassword!))
        {
            throw new BadRequestException("The new password must be different from the current one");
        }
        account.MustChangePassword = false;
        Ensure(await users.ChangePasswordAsync(account, request.CurrentPassword!, request.NewPassword!));
        return account;
    }

    public async Task<AccountResponse> RegisterAsync(RegistrationRequest request, CancellationToken cancellationToken)
    {
        Account owner = new() { UserName = request.Username!.Trim(), FullName = request.FullName!.Trim(), Role = AccountRole.Owner };
        await CreateOwnerAsync(request.OrganizationName!.Trim(), owner, request.Password!, cancellationToken);
        return owner.ToResponse();
    }

    internal async Task CreateOwnerAsync(string organizationName, Account owner, string password, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        owner.OrganizationId = await organizations.CreateOrganizationAsync(organizationName, cancellationToken);
        Ensure(await users.CreateAsync(owner, password));
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Account> FindCurrentAsync(CancellationToken cancellationToken)
    {
        return await db.Accounts.FindAsync([current.Id], cancellationToken) ?? throw new NotFoundException("Account not found");
    }

    private async Task<Account> FindVisibleAsync(long id, CancellationToken cancellationToken)
    {
        long organizationId = current.OrganizationId;
        long? institutionId = current.InstitutionId;
        return await db.Accounts
            .Where(account => account.Id == id && account.OrganizationId == organizationId)
            .Where(account => institutionId == null || account.InstitutionId == institutionId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Account not found");
    }

    private async Task<Account> FindManageableAsync(long id, CancellationToken cancellationToken)
    {
        if (id == current.Id)
        {
            throw new BadRequestException("You cannot manage your own account here");
        }
        Account account = await FindVisibleAsync(id, cancellationToken);
        await RequireCanManageAsync(account.Role, account.InstitutionId, cancellationToken);
        return account;
    }

    // Only the owner manages admin accounts, so one admin cannot take over another through a
    // password reset. Admins manage client accounts; a librarian only the staff of their
    // institution. Owners come from the startup seed or from registration.
    private async Task RequireCanManageAsync(AccountRole role, long? institutionId, CancellationToken cancellationToken)
    {
        if (role == AccountRole.Owner)
        {
            throw new ForbiddenException(ErrorCodes.RequiresOwner, "Owner accounts cannot be managed");
        }
        if (role == AccountRole.Admin && current.Role != AccountRole.Owner)
        {
            throw new ForbiddenException(ErrorCodes.RequiresOwner, "Only the owner can manage admin accounts");
        }
        if (role.IsOrganizationWide != institutionId is null)
        {
            string name = role.ToString().ToUpperInvariant();
            throw new BadRequestException(role.IsOrganizationWide
                ? $"{name} accounts cannot belong to an institution"
                : $"{name} accounts must belong to an institution");
        }
        if (institutionId is long id)
        {
            await guard.RequireInstitutionAsync(id, cancellationToken);
        }
        if (current.InstitutionId is null)
        {
            return;
        }
        if (current.Role != AccountRole.Librarian || role != AccountRole.Staff || current.InstitutionId != institutionId)
        {
            throw new ForbiddenException(ErrorCodes.RequiresAdmin, "Only an admin can manage this account");
        }
    }

    private static void Ensure(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }
        IdentityError error = result.Errors.First();
        throw error.Code switch
        {
            nameof(IdentityErrorDescriber.DuplicateUserName) => new ConflictException("Username already exists"),
            nameof(IdentityErrorDescriber.ConcurrencyFailure) => new ConflictException(
                ErrorCodes.ConcurrentModification, "The resource was modified by someone else. Reload and try again"),
            _ => new BadRequestException(error.Description),
        };
    }
}
