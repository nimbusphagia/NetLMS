using NetLMS.Application.Accounts;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Api.Authorization;

// Until a seeded or reset password is replaced, the account can only see itself and change it
internal sealed class PasswordChangeMiddleware(RequestDelegate next)
{
    private static readonly HashSet<string> Allowed = ["GET /api/auth/me", "POST /api/auth/password", "POST /api/auth/logout"];

    public Task InvokeAsync(HttpContext context)
    {
        if (context.User.HasClaim(AccountClaims.MustChangePassword, "true")
            && !Allowed.Contains($"{context.Request.Method} {context.Request.Path}"))
        {
            throw new ForbiddenException(ErrorCodes.PasswordChangeRequired, "You must change your password before continuing");
        }
        return next(context);
    }
}
