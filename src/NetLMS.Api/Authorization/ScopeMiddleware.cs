using System.Globalization;
using NetLMS.Application.Organizations;

namespace NetLMS.Api.Authorization;

// Checks every {institutionId} route value against the current account, so a new scoped endpoint
// is protected without remembering to. Runs before the role policies: out of scope is a 404 even
// where the role would be denied.
internal sealed class ScopeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AccessGuard guard)
    {
        // Non-numeric ids are left to model binding, which answers 400
        if (context.User.Identity?.IsAuthenticated == true
            && long.TryParse(context.GetRouteValue("institutionId") as string, NumberStyles.None, CultureInfo.InvariantCulture, out long institutionId))
        {
            await guard.RequireInstitutionAsync(institutionId, context.RequestAborted);
        }
        await next(context);
    }
}
