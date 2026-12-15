using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Accounts;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AccountService accounts, SignInManager<Account> signIn, IConfiguration configuration) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<AccountMeResponse> Login(LoginRequest request)
    {
        Account? account = await signIn.UserManager.FindByNameAsync(request.Username!);
        if (account is null || !(await signIn.PasswordSignInAsync(account, request.Password!, isPersistent: false, lockoutOnFailure: false)).Succeeded)
        {
            throw new UnauthorizedException("Bad credentials");
        }
        // The CSRF token leaving with this response must be bound to the account
        HttpContext.User = await signIn.CreateUserPrincipalAsync(account);
        return account.ToMeResponse();
    }

    // Answers as SpringLMS does with the public demo off
    [HttpPost("demo")]
    [AllowAnonymous]
    public void Demo()
    {
        throw new NotFoundException("Resource not found");
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<NoContentResult> Logout()
    {
        await signIn.SignOutAsync();
        HttpContext.User = new();
        return NoContent();
    }

    [HttpGet("me")]
    public Task<AccountMeResponse> Me(CancellationToken cancellationToken)
    {
        return accounts.FindMeAsync(cancellationToken);
    }

    [HttpPost("password")]
    public async Task<AccountMeResponse> ChangePassword(PasswordChangeRequest request, CancellationToken cancellationToken)
    {
        Account account = await accounts.ChangeOwnPasswordAsync(request, cancellationToken);
        await signIn.RefreshSignInAsync(account);
        return account.ToMeResponse();
    }

    // Open sign-up creates an organization per owner; only for the public demo
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AccountResponse>> Register(RegistrationRequest request, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("Registration:Open"))
        {
            throw new NotFoundException("Resource not found");
        }
        return StatusCode(StatusCodes.Status201Created, await accounts.RegisterAsync(request, cancellationToken));
    }
}
