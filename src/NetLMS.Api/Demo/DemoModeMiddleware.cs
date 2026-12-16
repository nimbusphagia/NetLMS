using System.Text.RegularExpressions;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Api.Demo;

// In the public demo every visitor shares one account, so what would lock the others out or leave
// the demo without its data is refused: signing in, accounts, institutions and libraries
internal sealed class DemoModeMiddleware(RequestDelegate next)
{
    private static readonly string[] Writes = ["POST", "PUT", "PATCH", "DELETE"];

    // Routing ignores case and a trailing slash, so the rules do too
    private static readonly (string[] Methods, Regex Path)[] Blocked =
    [
        (["POST"], Path("/api/auth/(login|register|password)")),
        (Writes, Path("/api/accounts(/.*)?")),
        // The institutions themselves; their catalog and visitors live under the same path
        (["POST"], Path("/api/institutions")),
        (["PUT"], Path("/api/institutions/[^/]+")),
        (["PATCH"], Path("/api/institutions/[^/]+/(de)?activate")),
        (["POST"], Path("/api/institutions/[^/]+/libraries")),
        (["PATCH"], Path("/api/libraries/[^/]+/(de)?activate")),
    ];

    public Task InvokeAsync(HttpContext context)
    {
        string method = context.Request.Method;
        string path = context.Request.Path.Value ?? "";
        if (Blocked.Any(rule => rule.Methods.Contains(method) && rule.Path.IsMatch(path)))
        {
            throw new ForbiddenException(ErrorCodes.DemoRestricted, "Not available in the demo");
        }
        return next(context);
    }

    private static Regex Path(string pattern)
    {
        return new($"^{pattern}/?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    }
}
