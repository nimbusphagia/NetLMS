using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Api.Demo;

// Caps each client address per minute: every request, the writes among them and the demo entries,
// which each open a session. Behind proxies the address comes from X-Forwarded-For, which
// ASPNETCORE_FORWARDEDHEADERS_ENABLED trusts.
internal static class DemoRateLimits
{
    public static IServiceCollection AddDemoRateLimits(this IServiceCollection services, DemoOptions demo)
    {
        return services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PerAddress(_ => true, demo.RequestsPerMinute),
                PerAddress(request => !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) && !HttpMethods.IsOptions(request.Method), demo.WritesPerMinute),
                PerAddress(request => HttpMethods.IsPost(request.Method) && request.Path.Equals("/api/auth/demo", StringComparison.OrdinalIgnoreCase), demo.EntriesPerMinute));
            options.OnRejected = async (context, cancellationToken) =>
            {
                HttpContext http = context.HttpContext;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    http.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                ProblemDetails problem = new() { Status = StatusCodes.Status429TooManyRequests, Detail = "Too many requests, try again in a moment" };
                problem.Extensions["code"] = ErrorCodes.RateLimited;
                await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new() { HttpContext = http, ProblemDetails = problem });
            };
        });
    }

    private static PartitionedRateLimiter<HttpContext> PerAddress(Func<HttpRequest, bool> counts, int limit)
    {
        return PartitionedRateLimiter.Create<HttpContext, string>(context => counts(context.Request)
            ? RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new() { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) })
            : RateLimitPartition.GetNoLimiter("uncounted"));
    }
}
