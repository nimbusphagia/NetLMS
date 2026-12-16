using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetLMS.Api.Authorization;
using NetLMS.Api.Demo;
using NetLMS.Api.Errors;
using NetLMS.Api.Serialization;
using NetLMS.Application;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common.Errors;
using NetLMS.Infrastructure;
using NetLMS.Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .WriteTo.Console());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<OwnerOptions>(builder.Configuration.GetSection(OwnerOptions.Section));
DemoOptions demo = builder.Configuration.GetSection(DemoOptions.Section).Get<DemoOptions>() ?? new();
builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection(DemoOptions.Section));
if (demo.Enabled)
{
    builder.Services.AddDemoRateLimits(demo);
}

builder.Services.AddScoped<ICurrentAccount, CurrentAccount>();
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .Services.Configure<AuthorizationOptions>(options => options.AddRolePolicies());
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemAuthorizationResultHandler>();
builder.Services.AddAntiforgery(options => options.HeaderName = Csrf.Header);

builder.Services
    .AddControllers(options =>
    {
        options.Filters.Add<Csrf.Filter>();
        options.Filters.Add<ValidationFilter>();
        options.ModelBinderProviders.Insert(0, new SnakeCaseEnumModelBinder.Provider());
        // Missing fields are the validators' to report, with their own messages
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
    {
        // Unreadable bodies and unconvertible parameters, which Spring answers alike
        var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateProblemDetails(context.HttpContext, StatusCodes.Status400BadRequest, detail: "Failed to read request");
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    });
builder.Services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    context.ProblemDetails.Instance = context.HttpContext.Request.Path;
    context.ProblemDetails.Extensions.TryAdd("code", ErrorCodes.ForStatus(context.ProblemDetails.Status ?? 500));
});
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<OwnerInitializer>().RunAsync(CancellationToken.None);
}

// Outside the exception handler, to log the status the client gets
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCsrfCookie();
if (demo.Enabled)
{
    app.UseRateLimiter();
    app.UseMiddleware<DemoModeMiddleware>();
}

app.UseAuthentication();
app.UseMiddleware<PasswordChangeMiddleware>();
app.UseMiddleware<ScopeMiddleware>();
app.UseAuthorization();

app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference().AllowAnonymous();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();
// The path and body of SpringLMS's health, which the uptime ping calls
app.MapHealthChecks("/actuator/health", new HealthCheckOptions
{
    ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(new { status = report.Status == HealthStatus.Healthy ? "UP" : "DOWN" }),
}).AllowAnonymous();

app.Run();

static void ConfigureJson(JsonSerializerOptions options)
{
    options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper));
    options.Converters.Add(new UtcDateTimeOffsetConverter());
}

public partial class Program;
