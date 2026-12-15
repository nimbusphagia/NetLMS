using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Api.Authorization;

// Answers with problems instead of the cookie's redirects; a denial names the least role the
// endpoint accepts, so the client can say who to ask
internal sealed class ProblemAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
        {
            throw new UnauthorizedException("Authentication required");
        }
        if (authorizeResult.Forbidden)
        {
            string? leastRole = authorizeResult.AuthorizationFailure?.FailedRequirements
                .OfType<RolesAuthorizationRequirement>()
                .Select(requirement => requirement.AllowedRoles.Last())
                .FirstOrDefault();
            throw new ForbiddenException(
                leastRole is null ? ErrorCodes.Forbidden : ErrorCodes.Requires(leastRole),
                "You do not have permission to perform this action");
        }
        return _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
