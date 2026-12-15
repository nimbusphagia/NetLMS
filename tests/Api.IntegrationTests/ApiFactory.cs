using FluentValidation;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(Api.IntegrationTests.ApiFactory))]

namespace Api.IntegrationTests;

// One SQL Server container for the whole run; the API migrates it on startup
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();

    // The API's clock; it only moves forward, so tests advance it rather than set it
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        // Started here, once: test classes asking for clients at the same time would each start a host
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString().Replace("Database=master", "Database=NetLMS"));
        builder.UseSetting("Owner:Password", "Owner-pass-123");
        builder.UseSetting("Registration:Open", "true");
        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(ContractController).Assembly);
            services.AddScoped<IValidator<ContractController.ItemRequest>, ContractController.ItemValidator>();
            services.AddSingleton<TimeProvider>(Clock);
            // Sessions keep the real clock, so moving the fake one days ahead does not expire them
            services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options => options.TimeProvider = TimeProvider.System);
            services.PostConfigure<SecurityStampValidatorOptions>(options => options.TimeProvider = TimeProvider.System);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
