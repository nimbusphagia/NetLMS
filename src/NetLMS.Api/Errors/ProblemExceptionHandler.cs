using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Api.Errors;

internal sealed class ProblemExceptionHandler(IProblemDetailsService problems, ILogger<ProblemExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        (int status, string code, string detail) = exception switch
        {
            AppException app => (StatusOf(app), app.Code, app.Message),
            DbUpdateConcurrencyException => (409, ErrorCodes.ConcurrentModification, "The resource was modified by someone else. Reload and try again"),
            // Concurrent writers that passed the services' checks meet the indexes
            DbUpdateException => (409, ErrorCodes.Conflict, "Data integrity violation"),
            _ => (500, ErrorCodes.InternalError, "Internal server error"),
        };
        if (status == 500)
        {
            logger.LogError(exception, "Unexpected error on {Path}", context.Request.Path);
        }

        ProblemDetails problem = new() { Status = status, Detail = detail };
        problem.Extensions["code"] = code;
        if (exception is AppException { Properties: var properties })
        {
            foreach (var (name, value) in properties)
            {
                problem.Extensions[name] = value;
            }
        }
        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new() { HttpContext = context, ProblemDetails = problem, Exception = exception });
    }

    private static int StatusOf(AppException exception)
    {
        return exception switch
        {
            BadRequestException => 400,
            UnauthorizedException => 401,
            ForbiddenException => 403,
            NotFoundException => 404,
            ConflictException => 409,
            _ => 500,
        };
    }
}
