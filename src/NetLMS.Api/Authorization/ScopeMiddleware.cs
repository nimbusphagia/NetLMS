using System.Globalization;
using NetLMS.Application.Organizations;

namespace NetLMS.Api.Authorization;

// Checks every {libraryId} and {institutionId} route value against the current account, so a new
// scoped endpoint is protected without remembering to. Runs before the role policies: out of scope
// is a 404 even where the role would be denied.
internal sealed class ScopeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AccessGuard guard)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            if (RouteId(context, "libraryId") is long libraryId)
            {
                await guard.RequireLibraryAsync(libraryId, context.RequestAborted);
            }
            if (RouteId(context, "institutionId") is long institutionId)
            {
                await guard.RequireInstitutionAsync(institutionId, context.RequestAborted);
            }
        }
        await next(context);
    }

    // Non-numeric ids are left to model binding, which answers 400
    private static long? RouteId(HttpContext context, string name)
    {
        return long.TryParse(context.GetRouteValue(name) as string, NumberStyles.None, CultureInfo.InvariantCulture, out long id) ? id : null;
    }
}
