using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetLMS.Application.Common;
using NetLMS.Application.Inventory;
using NetLMS.Domain.Accounts;
using NetLMS.Infrastructure.Identity;
using NetLMS.Infrastructure.Pdf;
using NetLMS.Infrastructure.Persistence;

namespace NetLMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<AuditInterceptor>();
        services.AddDbContext<AppDbContext>((provider, options) => options
            // A book with its contributors and tags in one query would repeat its row for each pair
            .UseSqlServer(configuration.GetConnectionString("Default"), sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
            .AddInterceptors(provider.GetRequiredService<AuditInterceptor>()));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddSingleton<ILabelSheet, QuestPdfLabelSheet>();
        services.AddDataProtection().SetApplicationName("NetLMS").PersistKeysToDbContext<AppDbContext>();

        services
            .AddIdentityCore<Account>(options =>
            {
                // The request validators set the password rules, as SpringLMS does
                options.Password = new() { RequiredLength = 8, RequiredUniqueChars = 1, RequireDigit = false, RequireLowercase = false, RequireUppercase = false, RequireNonAlphanumeric = false };
                options.User.AllowedUserNameCharacters = "";
                options.SignIn.RequireConfirmedAccount = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddClaimsPrincipalFactory<AccountClaimsPrincipalFactory>()
            .AddUserConfirmation<ActiveAccountConfirmation>();

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromHours(3);
        });
        // Every request checks the account's security stamp, so closing its sessions takes effect at once
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        return services;
    }
}
