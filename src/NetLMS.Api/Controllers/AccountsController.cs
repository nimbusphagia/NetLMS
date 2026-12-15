using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Api.Authorization;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Accounts;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/accounts")]
[Authorize(Policy = Policies.Librarian)]
public sealed class AccountsController(AccountService accounts) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<AccountResponse>> FindAll(
        long? institutionId, AccountRole? role, bool? active, [FromQuery] PageRequest pageable, CancellationToken cancellationToken)
    {
        return accounts.FindAllAsync(institutionId, role, active, pageable, cancellationToken);
    }

    [HttpGet("{accountId}")]
    public Task<AccountResponse> FindOne(long accountId, CancellationToken cancellationToken)
    {
        return accounts.FindOneAsync(accountId, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<AccountResponse>> Create(AccountCreateRequest request, CancellationToken cancellationToken)
    {
        return StatusCode(StatusCodes.Status201Created, await accounts.CreateAsync(request, cancellationToken));
    }

    [HttpPut("{accountId}")]
    public Task<AccountResponse> Edit(long accountId, AccountUpdateRequest request, CancellationToken cancellationToken)
    {
        return accounts.EditAsync(accountId, request, cancellationToken);
    }

    [HttpPatch("{accountId}/deactivate")]
    public Task<AccountResponse> Deactivate(long accountId, CancellationToken cancellationToken)
    {
        return accounts.SetActiveAsync(accountId, false, cancellationToken);
    }

    [HttpPatch("{accountId}/activate")]
    public Task<AccountResponse> Activate(long accountId, CancellationToken cancellationToken)
    {
        return accounts.SetActiveAsync(accountId, true, cancellationToken);
    }

    [HttpPost("{accountId}/password-reset")]
    public Task<AccountResponse> ResetPassword(long accountId, PasswordResetRequest request, CancellationToken cancellationToken)
    {
        return accounts.ResetPasswordAsync(accountId, request, cancellationToken);
    }
}
