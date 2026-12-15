using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Application.Inventory;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Catalog;

public sealed class BookService(IAppDbContext db, CatalogAccess access, LabelDataPolicy labelData)
{
    private static readonly SortFields<Book> Sort = new SortFields<Book>()
        .Add("id", book => book.Id)
        .Add("title", book => book.Title)
        .Add("author.lastName", book => book.Author!.LastName)
        .Add("author.firstName", book => book.Author!.FirstName)
        .Add("publisher.name", book => book.Publisher!.Name);

    public async Task<PagedResponse<BookResponse>> FindAllAsync(
        long? institutionId, BookFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        IQueryable<Book> query = Filter(access.In(db.Books, institutionId, filter.Scope), filter);
        if (filter.Stocked == true)
        {
            IQueryable<Copy> stock = db.Copies.OnShelves().InInstitution(RequireInstitution(institutionId), filter.LibraryId);
            query = query.Where(book => stock.Any(copy => copy.BookId == book.Id));
        }
        PagedResponse<Book> books = await WithDetail(query).SortBy(page, Sort, "id").ToPageAsync(page, cancellationToken);
        if (institutionId is not long institution)
        {
            return books.Map(book => book.ToResponse());
        }
        long[] ids = [.. books.Content.Select(book => book.Id)];
        Dictionary<long, CopyCount> copies = await db.Copies
            .InInstitution(institution, filter.LibraryId)
            .Where(copy => ids.Contains(copy.BookId))
            .CountOnShelvesByAsync(db, found => found.Copy.BookId, cancellationToken);
        return books.Map(book => book.ToResponse(copies.GetValueOrDefault(book.Id, CopyCount.None)));
    }

    // The whole catalog's stock, not just a page of it
    public async Task<StockSummary> SummarizeStockAsync(long? institutionId, long? libraryId, CancellationToken cancellationToken)
    {
        IQueryable<Copy> stock = db.Copies.InInstitution(RequireInstitution(institutionId), libraryId);
        long books = await stock.OnShelves().Select(copy => copy.BookId).Distinct().LongCountAsync(cancellationToken);
        return new(books, await stock.CountOnShelvesAsync(db, cancellationToken));
    }

    public async Task<BookResponse> FindOneAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        Book book = await WithDetail(access.Visible(db.Books, institutionId)).FirstOrDefaultAsync(book => book.Id == id, cancellationToken)
            ?? throw new NotFoundException("Book not found");
        return book.ToResponse();
    }

    public async Task<BookResponse> CreateAsync(long? institutionId, BookRequest request, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        Book book = new() { OrganizationId = access.OrganizationId, InstitutionId = institutionId, Title = request.Title! };
        await RequireUniqueIsbnAsync(book, request.Isbn, cancellationToken);
        await ApplyAsync(book, request, cancellationToken);
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);
        return await FindOneAsync(institutionId, book.Id, cancellationToken);
    }

    public async Task<BookResponse> EditAsync(long? institutionId, long id, BookRequest request, CancellationToken cancellationToken)
    {
        Book book = await FindOwnedAsync(institutionId, id, cancellationToken);
        await RequireUniqueIsbnAsync(book, request.Isbn, cancellationToken);
        List<LabelPart> changed = ChangedLabelParts(book, request);
        await labelData.RequireUnlockedAsync([id], changed, cancellationToken);
        await ApplyAsync(book, request, cancellationToken);
        await labelData.SaveAsync(changed.Count > 0 ? [id] : [], cancellationToken);
        return await FindOneAsync(institutionId, id, cancellationToken);
    }

    public async Task<BookResponse> SetActiveAsync(long? institutionId, long id, bool active, CancellationToken cancellationToken)
    {
        Book book = await FindOwnedAsync(institutionId, id, cancellationToken);
        book.Active = active;
        await db.SaveChangesAsync(cancellationToken);
        return await FindOneAsync(institutionId, id, cancellationToken);
    }

    private static long RequireInstitution(long? institutionId)
    {
        return institutionId ?? throw new BadRequestException("Only an institution's catalog has stock");
    }

    private static IQueryable<Book> Filter(IQueryable<Book> books, BookFilter filter)
    {
        if (filter.ContributorId is not null || filter.Role is not null)
        {
            books = books.Where(book => book.Contributors.Any(c =>
                (filter.ContributorId == null || c.AuthorId == filter.ContributorId) && (filter.Role == null || c.Role == filter.Role)));
        }
        if (filter.PublisherId is not null)
        {
            books = books.Where(book => book.PublisherId == filter.PublisherId);
        }
        if (filter.CollectionId is not null)
        {
            books = books.Where(book => book.CollectionId == filter.CollectionId);
        }
        if (filter.SeriesId is not null)
        {
            books = books.Where(book => book.SeriesId == filter.SeriesId);
        }
        if (filter.CategoryId is not null)
        {
            books = books.Where(book => book.CategoryId == filter.CategoryId);
        }
        if (filter.SubcategoryId is not null)
        {
            books = books.Where(book => book.SubcategoryId == filter.SubcategoryId);
        }
        if (filter.Dewey is string dewey)
        {
            books = books.Where(book => book.DeweyNumber!.StartsWith(dewey));
        }
        // Every tag, not any of them
        foreach (long tagId in filter.TagIds ?? [])
        {
            books = books.Where(book => book.Tags.Any(tag => tag.Id == tagId));
        }
        if (filter.Country is not null)
        {
            books = books.Where(book => book.Country == filter.Country);
        }
        if (filter.Active is not null)
        {
            books = books.Where(book => book.Active == filter.Active);
        }
        if (filter.Search is string search)
        {
            books = books.Where(book =>
                book.Title.Contains(search)
                || book.Isbn!.Contains(search)
                || book.Country!.Contains(search)
                || book.DeweyNumber!.Contains(search)
                || book.Publisher!.Name.Contains(search)
                || book.Collection!.Name.Contains(search)
                || book.Collection!.Code!.Contains(search)
                || book.Series!.Name.Contains(search)
                || book.Category!.Name.Contains(search)
                || book.Category!.Code.Contains(search)
                || book.Subcategory!.Name.Contains(search)
                || book.Subcategory!.Code.Contains(search)
                || book.Contributors.Any(c => (c.Author.FirstName + " " + (c.Author.LastName ?? "")).Contains(search))
                || book.Tags.Any(tag => tag.Name.Contains(search)));
        }
        return books;
    }

    private static IQueryable<Book> WithDetail(IQueryable<Book> books)
    {
        return books
            .Include(book => book.Contributors).ThenInclude(contributor => contributor.Author)
            .Include(book => book.Publisher)
            .Include(book => book.Collection)
            .Include(book => book.Series)
            .Include(book => book.Category)
            .Include(book => book.Subcategory)
            .Include(book => book.Tags)
            .AsNoTracking();
    }

    private async Task<Book> FindOwnedAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        return await access.Owned(db.Books, institutionId).Include(book => book.Tags).FirstOrDefaultAsync(book => book.Id == id, cancellationToken)
            ?? throw new NotFoundException("Book not found");
    }

    private async Task RequireUniqueIsbnAsync(Book book, string? isbn, CancellationToken cancellationToken)
    {
        if (isbn is not null
            && await access.Visible(db.Books, book.InstitutionId).AnyAsync(other => other.Isbn == isbn && other.Id != book.Id, cancellationToken))
        {
            throw new ConflictException("ISBN already exists");
        }
    }

    // References must be visible from the book's own scope
    private static List<LabelPart> ChangedLabelParts(Book book, BookRequest request)
    {
        List<LabelPart> parts = [];
        void Compare<T>(T current, T requested, LabelPart part)
        {
            if (!EqualityComparer<T>.Default.Equals(current, requested))
            {
                parts.Add(part);
            }
        }
        Compare(book.Title, request.Title, LabelPart.Title);
        Compare(book.AuthorId, request.AuthorId, LabelPart.AuthorLetters);
        Compare(book.CategoryId, request.CategoryId, LabelPart.Category);
        Compare(book.SubcategoryId, request.SubcategoryId, LabelPart.Subcategory);
        Compare(book.DeweyNumber, request.DeweyNumber, LabelPart.Dewey);
        Compare(book.CollectionVolume, request.CollectionVolume, LabelPart.CollectionVolume);
        Compare(book.SeriesVolume, request.SeriesVolume, LabelPart.SeriesVolume);
        return parts;
    }

    private async Task ApplyAsync(Book book, BookRequest request, CancellationToken cancellationToken)
    {
        long? scope = book.InstitutionId;
        List<(ContributorRole Role, long AuthorId)> contributors = [.. request.Contributors];
        long[] authorIds = [.. contributors.Select(contributor => contributor.AuthorId).Distinct()];
        HashSet<long> found = [.. await access.Visible(db.Authors, scope)
            .Where(author => authorIds.Contains(author.Id))
            .Select(author => author.Id)
            .ToListAsync(cancellationToken)];
        if (authorIds.Where(id => !found.Contains(id)).ToArray() is [long missing, ..])
        {
            throw new NotFoundException($"Author not found: {missing}");
        }
        if (request.PublisherId is long publisherId
            && !await access.Visible(db.Publishers, scope).AnyAsync(publisher => publisher.Id == publisherId, cancellationToken))
        {
            throw new NotFoundException($"Publisher not found: {publisherId}");
        }
        if (request.CollectionId is long collectionId)
        {
            if (request.PublisherId is null)
            {
                throw new BadRequestException("A collection requires a publisher");
            }
            if (!await access.Visible(db.Collections, scope)
                .AnyAsync(collection => collection.Id == collectionId && collection.PublisherId == request.PublisherId, cancellationToken))
            {
                throw new BadRequestException("Collection does not belong to this publisher");
            }
        }
        if (request.SeriesId is long seriesId)
        {
            if (request.AuthorId is null)
            {
                throw new BadRequestException("A series requires a writer");
            }
            if (!await access.Visible(db.Series, scope)
                .AnyAsync(series => series.Id == seriesId && series.AuthorId == request.AuthorId, cancellationToken))
            {
                throw new BadRequestException("Series does not belong to the first writer");
            }
        }
        if (request.SubcategoryId is long subcategoryId)
        {
            if (request.CategoryId is null)
            {
                throw new BadRequestException("A subcategory requires a category");
            }
            if (!await access.Visible(db.Subcategories, scope)
                .AnyAsync(subcategory => subcategory.Id == subcategoryId && subcategory.CategoryId == request.CategoryId, cancellationToken))
            {
                throw new BadRequestException("Subcategory does not belong to this category");
            }
        }
        if (request.CollectionVolume is not null && request.CollectionId is null)
        {
            throw new BadRequestException("A collection volume requires a collection");
        }
        if (request.SeriesVolume is not null && request.SeriesId is null)
        {
            throw new BadRequestException("A series volume requires a series");
        }
        if (request.CategoryId is long categoryId
            && !await access.Visible(db.Categories, scope).AnyAsync(category => category.Id == categoryId, cancellationToken))
        {
            throw new NotFoundException($"Category not found: {categoryId}");
        }
        List<Tag> tags = await access.Visible(db.Tags, scope).Where(tag => request.TagIds.Contains(tag.Id)).ToListAsync(cancellationToken);
        if (tags.Count != request.TagIds.Count)
        {
            throw new NotFoundException("Tag not found");
        }

        book.Title = request.Title!;
        book.Description = request.Description;
        book.AuthorId = request.AuthorId;
        book.Contributors.Clear();
        book.Contributors.AddRange(contributors.Select((contributor, position) =>
            new BookContributor { Position = position, AuthorId = contributor.AuthorId, Role = contributor.Role }));
        book.PublisherId = request.PublisherId;
        book.CollectionId = request.CollectionId;
        book.CollectionVolume = request.CollectionVolume;
        book.SeriesId = request.SeriesId;
        book.SeriesVolume = request.SeriesVolume;
        book.CategoryId = request.CategoryId;
        book.SubcategoryId = request.SubcategoryId;
        book.Country = request.Country;
        book.PublicationYear = request.PublicationYear;
        book.PageCount = request.PageCount;
        book.Isbn = request.Isbn;
        book.DeweyNumber = request.DeweyNumber;
        book.Tags.Clear();
        book.Tags.AddRange(tags);
    }
}
