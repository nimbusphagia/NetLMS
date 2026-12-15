using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Api.Authorization;

// Angular's double-submit: it reads the XSRF-TOKEN cookie and echoes it in the X-XSRF-TOKEN header
internal static class Csrf
{
    public const string Header = "X-XSRF-TOKEN";

    // On every response and once the endpoint ran, because the token is bound to the account and
    // signing in or out changes it
    public static IApplicationBuilder UseCsrfCookie(this IApplicationBuilder app)
    {
        return app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                AntiforgeryTokenSet tokens = context.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(context);
                context.Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions { HttpOnly = false, Path = "/" });
                return Task.CompletedTask;
            });
            return next(context);
        });
    }

    // Checks every unsafe method, answering Spring's 403 CSRF_INVALID instead of MVC's 400
    internal sealed class Filter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (context.ActionDescriptor.EndpointMetadata.OfType<IgnoreAntiforgeryTokenAttribute>().Any())
            {
                return;
            }
            if (!await antiforgery.IsRequestValidAsync(context.HttpContext))
            {
                throw new ForbiddenException(ErrorCodes.CsrfInvalid, "Missing or invalid CSRF token");
            }
        }
    }
}
