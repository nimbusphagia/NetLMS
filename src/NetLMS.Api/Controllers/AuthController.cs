using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NetLMS.Api.Demo;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Accounts;

namespace NetLMS.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AccountService accounts, SignInManager<Account> signIn, IConfiguration configuration, IOptions<DemoOptions> demo) : ControllerBase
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
        return await SignedInAsync(account);
    }

    // The public demo signs every visitor in as one seeded account, with no password asked
    [HttpPost("demo")]
    [AllowAnonymous]
    public async Task<AccountMeResponse> Demo()
    {
        if (!demo.Value.Enabled)
        {
            throw new NotFoundException("Resource not found");
        }
        // Missing while the nightly reset reloads the seed
        Account? account = await signIn.UserManager.FindByNameAsync(demo.Value.Username);
        if (account is not { Active: true })
        {
            throw new ServiceUnavailableException(ErrorCodes.DemoUnavailable, "The demo is being prepared, try again in a moment");
        }
        await signIn.SignInAsync(account, isPersistent: false);
        return await SignedInAsync(account);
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
    public async Task<AccountMeResponse> Me(CancellationToken cancellationToken)
    {
        return await accounts.FindMeAsync(cancellationToken) with { Demo = demo.Value.Enabled };
    }

    [HttpPost("password")]
    public async Task<AccountMeResponse> ChangePassword(PasswordChangeRequest request, CancellationToken cancellationToken)
    {
        Account account = await accounts.ChangeOwnPasswordAsync(request, cancellationToken);
        await signIn.RefreshSignInAsync(account);
        return account.ToMeResponse() with { Demo = demo.Value.Enabled };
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

    private async Task<AccountMeResponse> SignedInAsync(Account account)
    {
        // The CSRF token leaving with this response must be bound to the account
        HttpContext.User = await signIn.CreateUserPrincipalAsync(account);
        return account.ToMeResponse() with { Demo = demo.Value.Enabled };
    }
}
