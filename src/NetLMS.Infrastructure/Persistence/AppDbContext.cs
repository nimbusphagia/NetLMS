using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Domain;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Loans;
using NetLMS.Domain.Organizations;

namespace NetLMS.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<Account, long>(options), IAppDbContext, IDataProtectionKeyContext
{
    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<Institution> Institutions => Set<Institution>();

    public DbSet<Account> Accounts => Users;

    public DbSet<Author> Authors => Set<Author>();

    public DbSet<Publisher> Publishers => Set<Publisher>();

    public DbSet<Collection> Collections => Set<Collection>();

    public DbSet<Series> Series => Set<Series>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Subcategory> Subcategories => Set<Subcategory>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<Book> Books => Set<Book>();

    public DbSet<DeweyTag> DeweyTags => Set<DeweyTag>();

    public DbSet<MalagaEntry> MalagaEntries => Set<MalagaEntry>();

    public DbSet<Library> Libraries => Set<Library>();

    public DbSet<Shelf> Shelves => Set<Shelf>();

    public DbSet<Copy> Copies => Set<Copy>();

    public DbSet<CopyConditionEvent> CopyConditionEvents => Set<CopyConditionEvent>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<LabelScheme> LabelSchemes => Set<LabelScheme>();

    public DbSet<BookLabel> BookLabels => Set<BookLabel>();

    public DbSet<BookLabelRevision> BookLabelRevisions => Set<BookLabelRevision>();

    public DbSet<VisitorRole> VisitorRoles => Set<VisitorRole>();

    public DbSet<SchoolGrade> SchoolGrades => Set<SchoolGrade>();

    public DbSet<Visitor> Visitors => Set<Visitor>();

    public DbSet<VisitorIncidentType> VisitorIncidentTypes => Set<VisitorIncidentType>();

    public DbSet<VisitorIncident> VisitorIncidents => Set<VisitorIncident>();

    public DbSet<Loan> Loans => Set<Loan>();

    public DbSet<LoanLine> LoanLines => Set<LoanLine>();

    public IQueryable<VisitorStats> VisitorStats(DateTimeOffset now) => FromExpression(() => VisitorStats(now));

    public IQueryable<VisitorLibraryHistory> VisitorHistoryByLibrary(DateTimeOffset now) => FromExpression(() => VisitorHistoryByLibrary(now));

    public IQueryable<VisitorOpenLoans> VisitorOpenLoansByLibrary(DateTimeOffset now) => FromExpression(() => VisitorOpenLoansByLibrary(now));

    // The keys behind the session and CSRF cookies, so they outlive a restart
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Case and accent insensitive, so searches and unique indexes need no lower() or unaccent
        modelBuilder.UseCollation("Latin1_General_100_CI_AI");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        foreach (string function in new[] { nameof(VisitorStats), nameof(VisitorHistoryByLibrary), nameof(VisitorOpenLoansByLibrary) })
        {
            modelBuilder.HasDbFunction(typeof(AppDbContext).GetMethod(function, [typeof(DateTimeOffset)])!);
        }

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(type => type.ClrType.IsAssignableTo(typeof(Entity))))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.RowVersion)).IsRowVersion();
        }
        // Nothing is deleted in cascade; SQL Server would also reject the several cascade paths
        // that lead to an organization
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(type => type.GetForeignKeys()).Where(key => !key.IsOwnership))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }
}
