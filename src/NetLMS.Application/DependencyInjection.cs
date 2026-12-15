using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NetLMS.Application.Accounts;
using NetLMS.Application.Organizations;

namespace NetLMS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<AccessGuard>();
        services.AddScoped<IOrganizationApi, OrganizationApi>();
        services.AddScoped<InstitutionService>();
        services.AddScoped<AccountService>();
        services.AddScoped<OwnerInitializer>();
        return services;
    }
}
