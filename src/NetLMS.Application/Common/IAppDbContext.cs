using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Loans;
using NetLMS.Domain.Organizations;

namespace NetLMS.Application.Common;

public interface IAppDbContext
{
    DbSet<Organization> Organizations { get; }

    DbSet<Institution> Institutions { get; }

    DbSet<Account> Accounts { get; }

    DbSet<Author> Authors { get; }

    DbSet<Publisher> Publishers { get; }

    DbSet<Collection> Collections { get; }

    DbSet<Series> Series { get; }

    DbSet<Category> Categories { get; }

    DbSet<Subcategory> Subcategories { get; }

    DbSet<Tag> Tags { get; }

    DbSet<Book> Books { get; }

    DbSet<DeweyTag> DeweyTags { get; }

    DbSet<MalagaEntry> MalagaEntries { get; }

    DbSet<Library> Libraries { get; }

    DbSet<Shelf> Shelves { get; }

    DbSet<Copy> Copies { get; }

    DbSet<CopyConditionEvent> CopyConditionEvents { get; }

    DbSet<StockMovement> StockMovements { get; }

    DbSet<LabelScheme> LabelSchemes { get; }

    DbSet<BookLabel> BookLabels { get; }

    DbSet<BookLabelRevision> BookLabelRevisions { get; }

    DbSet<VisitorRole> VisitorRoles { get; }

    DbSet<SchoolGrade> SchoolGrades { get; }

    DbSet<Visitor> Visitors { get; }

    DbSet<VisitorIncidentType> VisitorIncidentTypes { get; }

    DbSet<VisitorIncident> VisitorIncidents { get; }

    DbSet<Loan> Loans { get; }

    DbSet<LoanLine> LoanLines { get; }

    // The reputation and the loans out depend on the time, so they are functions of it rather than views
    IQueryable<VisitorStats> VisitorStats(DateTimeOffset now);

    IQueryable<VisitorLibraryHistory> VisitorHistoryByLibrary(DateTimeOffset now);

    IQueryable<VisitorOpenLoans> VisitorOpenLoansByLibrary(DateTimeOffset now);

    DatabaseFacade Database { get; }

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
