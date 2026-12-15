using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed class PublisherService(IAppDbContext db, CatalogAccess access)
{
    private static readonly SortFields<Publisher> Sort = new SortFields<Publisher>()
        .Add("id", publisher => publisher.Id)
        .Add("name", publisher => publisher.Name);

    public Task<PagedResponse<PublisherResponse>> FindAllAsync(
        long? institutionId, CatalogScope scope, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        search = search.TrimToNull();
        return access.In(db.Publishers, institutionId, scope)
            .Where(publisher => search == null || publisher.Name.Contains(search))
            .SortBy(page, Sort, "id")
            .Select(publisher => publisher.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<PublisherResponse> CreateAsync(long? institutionId, PublisherRequest request, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        Publisher publisher = new() { OrganizationId = access.OrganizationId, InstitutionId = institutionId, Name = request.Name! };
        await RequireUniqueAsync(publisher, cancellationToken);
        db.Publishers.Add(publisher);
        await db.SaveChangesAsync(cancellationToken);
        return publisher.ToResponse();
    }

    public async Task<PublisherResponse> EditAsync(long? institutionId, long id, PublisherRequest request, CancellationToken cancellationToken)
    {
        Publisher publisher = await FindOwnedAsync(institutionId, id, cancellationToken);
        publisher.Name = request.Name!;
        await RequireUniqueAsync(publisher, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return publisher.ToResponse();
    }

    public async Task DeleteAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        Publisher publisher = await FindOwnedAsync(institutionId, id, cancellationToken);
        if (await db.Books.AnyAsync(book => book.PublisherId == id, cancellationToken)
            || await db.Collections.AnyAsync(collection => collection.PublisherId == id, cancellationToken))
        {
            throw new ConflictException("Publisher has books or collections and cannot be deleted");
        }
        db.Publishers.Remove(publisher);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Publisher> FindOwnedAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        return await access.Owned(db.Publishers, institutionId).FirstOrDefaultAsync(publisher => publisher.Id == id, cancellationToken)
            ?? throw new NotFoundException("Publisher not found");
    }

    private async Task RequireUniqueAsync(Publisher publisher, CancellationToken cancellationToken)
    {
        bool taken = await access.Visible(db.Publishers, publisher.InstitutionId).AnyAsync(
            other => other.Name == publisher.Name && other.Id != publisher.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException("Publisher name already exists");
        }
    }
}
