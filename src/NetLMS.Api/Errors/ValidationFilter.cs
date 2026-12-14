using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Api.Errors;

// Runs the FluentValidation validator of each action argument that has one, answering as Spring's
// @Valid does: one message per field, under the field's JSON name
internal sealed class ValidationFilter(ProblemDetailsFactory problems) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        Dictionary<string, string> errors = [];
        foreach (object? argument in context.ActionArguments.Values)
        {
            if (argument is null
                || context.HttpContext.RequestServices.GetService(typeof(IValidator<>).MakeGenericType(argument.GetType())) is not IValidator validator)
            {
                continue;
            }
            ValidationResult result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            foreach (ValidationFailure failure in result.Errors)
            {
                errors.TryAdd(JsonName(failure.PropertyName), failure.ErrorMessage);
            }
        }
        if (errors.Count == 0)
        {
            await next();
            return;
        }

        ProblemDetails problem = problems.CreateProblemDetails(context.HttpContext, StatusCodes.Status400BadRequest, detail: "Validation failed");
        problem.Extensions["code"] = ErrorCodes.ValidationFailed;
        problem.Extensions["errors"] = errors;
        context.Result = new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }

    // Items[0].BookId -> items[0].bookId
    private static string JsonName(string propertyName)
    {
        return string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
    }
}
