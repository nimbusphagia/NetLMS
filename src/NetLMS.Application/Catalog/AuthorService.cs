using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed class AuthorService(IAppDbContext db, CatalogAccess access, LabelDataPolicy labelData)
{
    private static readonly SortFields<Author> Sort = new SortFields<Author>()
        .Add("id", author => author.Id)
        .Add("firstName", author => author.FirstName)
        .Add("lastName", author => author.LastName);

    public Task<PagedResponse<AuthorResponse>> FindAllAsync(
        long? institutionId, CatalogScope scope, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        search = search.TrimToNull();
        return access.In(db.Authors, institutionId, scope)
            .Where(author => search == null || (author.FirstName + " " + (author.LastName ?? "")).Contains(search))
            .SortBy(page, Sort, "id")
            .Select(author => author.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<AuthorResponse> CreateAsync(long? institutionId, AuthorRequest request, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        Author author = new()
        {
            OrganizationId = access.OrganizationId,
            InstitutionId = institutionId,
            FirstName = request.FirstName!,
            LastName = request.LastName,
        };
        await RequireUniqueAsync(author, cancellationToken);
        db.Authors.Add(author);
        await db.SaveChangesAsync(cancellationToken);
        return author.ToResponse();
    }

    public async Task<AuthorResponse> EditAsync(long? institutionId, long id, AuthorRequest request, CancellationToken cancellationToken)
    {
        Author author = await FindOwnedAsync(institutionId, id, cancellationToken);
        bool renamed = author.FirstName != request.FirstName || author.LastName != request.LastName;
        author.FirstName = request.FirstName!;
        author.LastName = request.LastName;
        await RequireUniqueAsync(author, cancellationToken);
        List<long> bookIds = renamed ? await db.Books.Where(book => book.AuthorId == id).Select(book => book.Id).ToListAsync(cancellationToken) : [];
        await labelData.RequireUnlockedAsync(bookIds, [LabelPart.AuthorLetters], cancellationToken);
        await labelData.SaveAsync(bookIds, cancellationToken);
        return author.ToResponse();
    }

    public async Task DeleteAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        Author author = await FindOwnedAsync(institutionId, id, cancellationToken);
        if (await db.Books.AnyAsync(book => book.Contributors.Any(c => c.AuthorId == id), cancellationToken)
            || await db.Series.AnyAsync(series => series.AuthorId == id, cancellationToken))
        {
            throw new ConflictException("Author has books or series and cannot be deleted");
        }
        db.Authors.Remove(author);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Author> FindOwnedAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        return await access.Owned(db.Authors, institutionId).FirstOrDefaultAsync(author => author.Id == id, cancellationToken)
            ?? throw new NotFoundException("Author not found");
    }

    private async Task RequireUniqueAsync(Author author, CancellationToken cancellationToken)
    {
        bool taken = await access.Visible(db.Authors, author.InstitutionId).AnyAsync(
            other => other.FirstName == author.FirstName && other.LastName == author.LastName && other.Id != author.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException("Author already exists");
        }
    }
}
