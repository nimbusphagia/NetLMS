using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

// Series live under an author the scope can see, shared or its own
public sealed class SeriesService(IAppDbContext db, CatalogAccess access)
{
    private static readonly SortFields<Series> Sort = new SortFields<Series>()
        .Add("id", series => series.Id)
        .Add("name", series => series.Name);

    public async Task<PagedResponse<SeriesResponse>> FindAllAsync(
        long? institutionId, long authorId, CatalogScope scope, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        await RequireAuthorAsync(institutionId, authorId, cancellationToken);
        search = search.TrimToNull();
        return await access.In(db.Series, institutionId, scope)
            .Where(series => series.AuthorId == authorId)
            .Where(series => search == null || series.Name.Contains(search))
            .SortBy(page, Sort, "id")
            .Select(series => series.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<SeriesResponse> CreateAsync(long? institutionId, long authorId, SeriesRequest request, CancellationToken cancellationToken)
    {
        await RequireAuthorAsync(institutionId, authorId, cancellationToken);
        access.RequireWriter(institutionId);
        Series series = new() { OrganizationId = access.OrganizationId, InstitutionId = institutionId, AuthorId = authorId, Name = request.Name! };
        await RequireUniqueAsync(series, cancellationToken);
        db.Series.Add(series);
        await db.SaveChangesAsync(cancellationToken);
        return series.ToResponse();
    }

    public async Task<SeriesResponse> EditAsync(
        long? institutionId, long authorId, long id, SeriesRequest request, CancellationToken cancellationToken)
    {
        Series series = await FindOwnedAsync(institutionId, authorId, id, cancellationToken);
        series.Name = request.Name!;
        await RequireUniqueAsync(series, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return series.ToResponse();
    }

    public async Task DeleteAsync(long? institutionId, long authorId, long id, CancellationToken cancellationToken)
    {
        Series series = await FindOwnedAsync(institutionId, authorId, id, cancellationToken);
        if (await db.Books.AnyAsync(book => book.SeriesId == id, cancellationToken))
        {
            throw new ConflictException("Series has books and cannot be deleted");
        }
        db.Series.Remove(series);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task RequireAuthorAsync(long? institutionId, long authorId, CancellationToken cancellationToken)
    {
        if (!await access.Visible(db.Authors, institutionId).AnyAsync(author => author.Id == authorId, cancellationToken))
        {
            throw new NotFoundException("Author not found");
        }
    }

    private async Task<Series> FindOwnedAsync(long? institutionId, long authorId, long id, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        return await access.Owned(db.Series, institutionId)
            .FirstOrDefaultAsync(series => series.Id == id && series.AuthorId == authorId, cancellationToken)
            ?? throw new NotFoundException("Series not found");
    }

    private async Task RequireUniqueAsync(Series series, CancellationToken cancellationToken)
    {
        bool taken = await access.Visible(db.Series, series.InstitutionId).AnyAsync(
            other => other.AuthorId == series.AuthorId && other.Name == series.Name && other.Id != series.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException("Series name already exists for this author");
        }
    }
}
