using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Inventory;
using NetLMS.Application.Loans;
using NetLMS.Application.Organizations;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Loans;

namespace NetLMS.DemoSeed;

internal sealed record SeedLibrary(long Id, string Name, long InstitutionId, Account Librarian, Account Staff, GradeLevel? Level, int Busy)
{
    public Dictionary<string, long> Shelves { get; } = [];

    // Books whose label was already attempted when their first copies arrived
    public HashSet<long> Labelled { get; } = [];
}

internal sealed record SeedBook(long Id, long? InstitutionId, BookData Data);

// The catalog and the copies: set up the day before the school year starts, then the copies arrive
// in purchases and donations, and each institution's librarian labels them
internal sealed partial class DemoSeed(Seeder seeder, Account owner)
{
    private readonly List<SeedLibrary> _libraries = [];
    private readonly Dictionary<string, SeedBook> _books = [];
    private readonly Dictionary<string, long> _authors = [];
    private readonly Dictionary<string, long> _publishers = [];
    private readonly Dictionary<string, long> _collections = [];
    private readonly Dictionary<string, long> _series = [];
    private readonly Dictionary<string, long> _categories = [];
    private readonly Dictionary<string, long> _subcategories = [];
    private readonly Dictionary<string, long> _tags = [];
    private long _sanMartin;
    private long _santaRosa;

    public async Task RunAsync()
    {
        DateTimeOffset start = seeder.SchoolTime(DemoData.BatchDaysAgo.Max());
        seeder.At(start - TimeSpan.FromDays(1), SetUpAsync);
        await seeder.RunAsync();
    }

    private async Task SetUpAsync()
    {
        _sanMartin = await InstitutionAsync(DemoData.Institution);
        _santaRosa = await InstitutionAsync(DemoData.OtherInstitution);
        (Account smLibrarian, Account smStaff) = await AccountsAsync(_sanMartin, "sanmartin", "San Martín");
        (Account srLibrarian, Account srStaff) = await AccountsAsync(_santaRosa, "santarosa", "Santa Rosa");

        Dictionary<string, long> templates = await seeder.Read((db, ct) => db.LabelSchemes
            .Where(scheme => scheme.OrganizationId == null)
            .ToDictionaryAsync(scheme => scheme.Name, scheme => scheme.Id, ct));
        await LibraryAsync(new(0, "Biblioteca Primaria", _sanMartin, smLibrarian, smStaff, GradeLevel.Primary, 5), templates["Spring"]);
        await LibraryAsync(new(0, "Biblioteca Secundaria", _sanMartin, smLibrarian, smStaff, GradeLevel.Secondary, 4), templates["Spring"]);
        await LibraryAsync(new(0, "Biblioteca Central", _santaRosa, srLibrarian, srStaff, null, 4), templates["Native"]);

        await CatalogAsync();
        await IncidentTypesAsync();
        ScheduleEntries();
        seeder.At(seeder.SchoolTime(158), VisitorsAsync);
    }

    private async Task<long> InstitutionAsync(string name)
    {
        return (await seeder.As<InstitutionService, InstitutionResponse>(owner, (service, ct) => service.CreateAsync(new(name, DemoData.TimeZone), ct))).Id;
    }

    // Seeded accounts skip the password change, so the demo account can be used at once
    private async Task<(Account Librarian, Account Staff)> AccountsAsync(long institutionId, string prefix, string school)
    {
        foreach ((string suffix, string role, AccountRole accountRole) in new[] { ("bibliotecario", "Bibliotecario", AccountRole.Librarian), ("staff", "Staff", AccountRole.Staff) })
        {
            await seeder.As<AccountService, AccountResponse>(owner, (service, ct) => service.CreateAsync(
                new($"{prefix}.{suffix}", $"{role} {school}", DemoData.Password, accountRole, institutionId), ct));
        }
        List<Account> accounts = await seeder.As<IAppDbContext, List<Account>>(owner, async (db, ct) =>
        {
            await db.Accounts.Where(account => account.InstitutionId == institutionId).ExecuteUpdateAsync(set => set.SetProperty(account => account.MustChangePassword, false), ct);
            return await db.Accounts.AsNoTracking().Where(account => account.InstitutionId == institutionId).ToListAsync(ct);
        });
        return (accounts.Single(account => account.Role == AccountRole.Librarian), accounts.Single(account => account.Role == AccountRole.Staff));
    }

    // Secundaria has no children's books, so no shelf for them
    private async Task LibraryAsync(SeedLibrary library, long schemeId)
    {
        long id = (await seeder.As<LibraryService, LibraryResponse>(owner, (service, ct) => service.CreateAsync(library.InstitutionId, new(library.Name, schemeId), ct))).Id;
        SeedLibrary created = library with { Id = id };
        created.Shelves["General"] = (await seeder.Read((db, ct) => db.Shelves.SingleAsync(shelf => shelf.LibraryId == id, ct))).Id;
        foreach (string shelf in DemoData.Shelves.Where(shelf => !(library.Level == GradeLevel.Secondary && shelf == "Infantil")))
        {
            created.Shelves[shelf] = (await seeder.As<ShelfService, ShelfResponse>(owner, (service, ct) => service.CreateAsync(id, new(shelf, null), ct))).Id;
        }
        _libraries.Add(created);
    }

    private async Task CatalogAsync()
    {
        foreach ((string first, string? last) in DemoData.Authors)
        {
            _authors[last ?? first] = (await seeder.As<AuthorService, AuthorResponse>(owner, (service, ct) => service.CreateAsync(null, new(first, last), ct))).Id;
        }
        foreach (string name in DemoData.Publishers)
        {
            _publishers[name] = (await seeder.As<PublisherService, PublisherResponse>(owner, (service, ct) => service.CreateAsync(null, new(name), ct))).Id;
        }
        foreach ((string name, string? code, string publisher) in DemoData.Collections)
        {
            _collections[name] = (await seeder.As<CollectionService, CollectionResponse>(owner, (service, ct) => service.CreateAsync(null, _publishers[publisher], new(name, code), ct))).Id;
        }
        foreach ((string name, string author) in DemoData.Series)
        {
            _series[name] = (await seeder.As<SeriesService, SeriesResponse>(owner, (service, ct) => service.CreateAsync(null, _authors[author], new(name), ct))).Id;
        }
        foreach ((string name, string code) in DemoData.Categories)
        {
            _categories[code] = (await seeder.As<CategoryService, CategoryResponse>(owner, (service, ct) => service.CreateAsync(null, new(name, code), ct))).Id;
        }
        foreach ((string name, string code, string category) in DemoData.Subcategories)
        {
            _subcategories[code] = (await seeder.As<SubcategoryService, SubcategoryResponse>(owner, (service, ct) => service.CreateAsync(null, _categories[category], new(name, code), ct))).Id;
        }
        foreach (string name in new[] { "Plan lector", "Clásico", "Premio Nobel" })
        {
            _tags[name] = (await seeder.As<TagService, TagResponse>(owner, (service, ct) => service.CreateAsync(null, new(name), ct))).Id;
        }
        foreach (BookData book in DemoData.Books)
        {
            await BookAsync(null, book);
        }

        _publishers[DemoData.OwnPublisher] = (await seeder.As<PublisherService, PublisherResponse>(owner, (service, ct) => service.CreateAsync(_sanMartin, new(DemoData.OwnPublisher), ct))).Id;
        (string ownFirst, string ownLast) = DemoData.OwnAuthor;
        _authors[ownLast] = (await seeder.As<AuthorService, AuthorResponse>(owner, (service, ct) => service.CreateAsync(_sanMartin, new(ownFirst, ownLast), ct))).Id;
        foreach (var own in DemoData.OwnBooks)
        {
            await BookAsync(_sanMartin, new(own.Title, own.Author, DemoData.OwnPublisher, null, null, null, null, "NAR", own.Subcategory, own.Dewey, "PE", own.Year, own.Pages, own.Isbn));
        }
    }

    private async Task BookAsync(long? institutionId, BookData book)
    {
        long id = (await seeder.As<BookService, BookResponse>(owner, (service, ct) => service.CreateAsync(institutionId, Request(book), ct))).Id;
        _books[book.Title] = new(id, institutionId, book);
    }

    private BookRequest Request(BookData book)
    {
        List<long> tags = [];
        if (DemoData.ReadingPlan.Contains(book.Title))
        {
            tags.Add(_tags["Plan lector"]);
        }
        if (book.Year < 1950)
        {
            tags.Add(_tags["Clásico"]);
        }
        if (book.Author is string nobel && DemoData.NobelAuthors.Contains(nobel))
        {
            tags.Add(_tags["Premio Nobel"]);
        }
        return new(
            book.Title,
            null,
            book.Author is string author ? [_authors[author]] : [],
            book.Title is "Matilda" or "Charlie y la fábrica de chocolate" ? [_authors["Blake"]] : [],
            [],
            [],
            _publishers[book.Publisher],
            book.Collection is string collection ? _collections[collection] : null,
            book.CollectionVolume,
            book.Series is string series ? _series[series] : null,
            book.SeriesVolume,
            _categories[book.Category],
            book.Subcategory is string subcategory ? _subcategories[subcategory] : null,
            book.Country,
            book.Year,
            book.Pages,
            Isbn13(book.Isbn),
            book.Dewey,
            tags);
    }

    // The check digit the app validates, from the first twelve digits
    private static string Isbn13(string digits)
    {
        string first = digits[..12];
        int sum = first.Select((digit, i) => (digit - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
        return first + (10 - sum % 10) % 10;
    }

    // Each copy arrives in one of the library's batches: most with the purchase at the start of the
    // year, the rest in later purchases and donations. Secundaria skips the children's books and
    // Santa Rosa holds about two thirds of the catalog.
    private void ScheduleEntries()
    {
        foreach (SeedLibrary library in _libraries)
        {
            Dictionary<int, List<(SeedBook Book, string Shelf)>> batches = [];
            foreach (SeedBook book in _books.Values.Where(book => book.InstitutionId is null || book.InstitutionId == library.InstitutionId))
            {
                string shelf = ShelfOf(book.Data);
                if (!library.Shelves.ContainsKey(shelf) || (library.InstitutionId == _santaRosa && book.Id % 3 == 0))
                {
                    continue;
                }
                for (long n = 0; n < 1 + (book.Id + library.Id) % 3; n++)
                {
                    int daysAgo = seeder.Pick(DemoData.BatchDaysAgo);
                    batches.TryAdd(daysAgo, []);
                    batches[daysAgo].Add((book, shelf));
                }
            }
            int first = batches.Keys.Max();
            foreach ((int daysAgo, List<(SeedBook Book, string Shelf)> copies) in batches)
            {
                (string notes, MovementReason reason) = daysAgo == first ? ("Compra de inicio de año", MovementReason.Purchase) : seeder.Pick(DemoData.LaterEntries);
                StockEntryRequest request = new(reason, notes, [.. copies
                    .GroupBy(copy => copy.Book.Id)
                    .OrderBy(group => group.Key)
                    .Select(group => new StockEntryItemRequest(group.Key, group.Count(), library.Shelves[group.First().Shelf], null))]);
                seeder.At(seeder.SchoolTime(daysAgo), () => EntryAsync(library, request));
            }
        }
    }

    private static string ShelfOf(BookData book)
    {
        return book.Collection is "Alfaguara Infantil" or "El Barco de Vapor" ? "Infantil" : book.Category switch
        {
            "NAR" => "Narrativa",
            "POE" or "TEA" => "Poesía y teatro",
            "HIS" => "Historietas",
            "INF" => "Informativos",
            "CON" => "Consulta",
            _ => "General",
        };
    }

    // The librarian labels each new book as its first copies arrive, and sticks the labels on the
    // next school day, except on the last batch, still waiting on the cart
    private async Task EntryAsync(SeedLibrary library, StockEntryRequest request)
    {
        StockEntryResponse entry = await seeder.As<StockMovementService, StockEntryResponse>(library.Librarian, (service, ct) => service.RegisterEntryAsync(library.Id, request, ct));
        foreach (long bookId in entry.Copies.Select(copy => copy.BookId).Distinct().Where(library.Labelled.Add))
        {
            await LabelAsync(library, _books.Values.Single(book => book.Id == bookId));
        }
        if (seeder.Current < seeder.Now - TimeSpan.FromDays(5))
        {
            long[] copyIds = [.. entry.Copies.Select(copy => copy.CopyId)];
            seeder.At(seeder.SchoolTime(NextSchoolDay(seeder.DayOf(seeder.Current))), () => PlaceAsync(library, library.Librarian, copyIds));
        }
    }

    private static DateOnly NextSchoolDay(DateOnly day)
    {
        DateOnly next = day.AddDays(1);
        return next.AddDays(next.DayOfWeek switch { DayOfWeek.Saturday => 2, DayOfWeek.Sunday => 1, _ => 0 });
    }

    // The library's scheme with the derived values and the author's Malaga code. A book missing a
    // required part (Native needs an author and a subcategory) stays without a label, and one whose
    // code another book has takes the first free alternative, trying the title's first.
    private async Task LabelAsync(SeedLibrary library, SeedBook book)
    {
        LabelSuggestion suggestion = await seeder.As<LabelService, LabelSuggestion>(library.Librarian, (service, ct) => service.SuggestAsync(library.Id, book.Id, null, ct));
        Dictionary<LabelPart, string?> requested = [];
        if (suggestion.Parts.FirstOrDefault(part => part.Part == LabelPart.AuthorMalaga) is PartSuggestion malaga
            && (DemoData.Malaga.GetValueOrDefault(book.Data.Author ?? "") ?? malaga.Malaga.FirstOrDefault()?.Code) is string code)
        {
            requested[LabelPart.AuthorMalaga] = code;
        }
        if (suggestion.Missing.Any(part => !requested.ContainsKey(part)))
        {
            return;
        }
        if (await TryLabelAsync(library, book, requested) is not ConflictException { Properties: var properties }
            || properties.GetValueOrDefault("alternatives") is not Dictionary<LabelPart, IReadOnlyList<string>> alternatives)
        {
            return;
        }
        foreach ((LabelPart part, IReadOnlyList<string> values) in alternatives.OrderBy(alternative => alternative.Key != LabelPart.Title))
        {
            foreach (string value in values)
            {
                if (await TryLabelAsync(library, book, new Dictionary<LabelPart, string?>(requested) { [part] = value }) is null)
                {
                    return;
                }
            }
        }
    }

    private async Task<ConflictException?> TryLabelAsync(SeedLibrary library, SeedBook book, Dictionary<LabelPart, string?> requested)
    {
        try
        {
            await seeder.As<LabelService, BookLabelResponse>(library.Librarian, (service, ct) => service.CreateAsync(library.Id, book.Id, requested, ct));
            return null;
        }
        catch (ConflictException conflict)
        {
            return conflict;
        }
    }

    // The copies still on the shelves whose book has an up-to-date label
    private async Task PlaceAsync(SeedLibrary library, Account by, IReadOnlyCollection<long> copyIds)
    {
        List<PlacedLabel?> placed = await seeder.Read(async (db, ct) =>
        {
            var copies = await db.Copies
                .Where(copy => copyIds.Contains(copy.Id) && (copy.Status == CopyStatus.Available || copy.Status == CopyStatus.OnLoan))
                .Select(copy => new { copy.Id, copy.BookId, copy.Iteration })
                .ToListAsync(ct);
            long[] bookIds = [.. copies.Select(copy => copy.BookId).Distinct()];
            Dictionary<long, BookLabel> patterns = await db.BookLabels
                .Where(pattern => pattern.LibraryId == library.Id && bookIds.Contains(pattern.BookId) && !pattern.Outdated)
                .ToDictionaryAsync(pattern => pattern.BookId, ct);
            return copies
                .Where(copy => patterns.ContainsKey(copy.BookId))
                .Select(copy => (PlacedLabel?)new PlacedLabel(copy.Id, patterns[copy.BookId].TextFor(copy.Iteration)))
                .ToList();
        });
        if (placed.Count > 0)
        {
            await seeder.As<LabelService, List<CopyLabelResponse>>(by, (service, ct) => service.MarkPlacedAsync(library.Id, placed, ct));
        }
    }
}
