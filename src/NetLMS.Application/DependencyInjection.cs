using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NetLMS.Application.Accounts;
using NetLMS.Application.Catalog;
using NetLMS.Application.Inventory;
using NetLMS.Application.Loans;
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
        services.AddScoped<CatalogAccess>();
        services.AddScoped<LabelDataPolicy>();
        services.AddScoped<AuthorService>();
        services.AddScoped<PublisherService>();
        services.AddScoped<CollectionService>();
        services.AddScoped<SeriesService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<SubcategoryService>();
        services.AddScoped<TagService>();
        services.AddScoped<BookService>();
        services.AddScoped<DeweyTagService>();
        services.AddScoped<LabelService>();
        services.AddScoped<LabelSchemeService>();
        services.AddScoped<LibraryService>();
        services.AddScoped<ShelfService>();
        services.AddScoped<CopyService>();
        services.AddScoped<StockMovementService>();
        services.AddScoped<IInventoryApi, InventoryApi>();
        services.AddScoped<ILoanApi, LoanApi>();
        services.AddScoped<VisitorRuleService>();
        services.AddScoped<VisitorService>();
        services.AddScoped<IncidentService>();
        services.AddScoped<LoanService>();
        services.AddScoped<ActivityService>();
        return services;
    }
}
