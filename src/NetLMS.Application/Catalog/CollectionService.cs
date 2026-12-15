using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

// Collections live under a publisher the scope can see, shared or its own
public sealed class CollectionService(IAppDbContext db, CatalogAccess access)
{
    private static readonly SortFields<Collection> Sort = new SortFields<Collection>()
        .Add("id", collection => collection.Id)
        .Add("name", collection => collection.Name)
        .Add("code", collection => collection.Code);

    public async Task<PagedResponse<CollectionResponse>> FindAllAsync(
        long? institutionId, long publisherId, CatalogScope scope, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        await RequirePublisherAsync(institutionId, publisherId, cancellationToken);
        search = search.TrimToNull();
        return await access.In(db.Collections, institutionId, scope)
            .Where(collection => collection.PublisherId == publisherId)
            .Where(collection => search == null || collection.Name.Contains(search) || collection.Code!.Contains(search))
            .SortBy(page, Sort, "id")
            .Select(collection => collection.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<CollectionResponse> CreateAsync(
        long? institutionId, long publisherId, CollectionRequest request, CancellationToken cancellationToken)
    {
        await RequirePublisherAsync(institutionId, publisherId, cancellationToken);
        access.RequireWriter(institutionId);
        Collection collection = new()
        {
            OrganizationId = access.OrganizationId,
            InstitutionId = institutionId,
            PublisherId = publisherId,
            Name = request.Name!,
            Code = request.Code,
        };
        await RequireUniqueAsync(collection, cancellationToken);
        db.Collections.Add(collection);
        await db.SaveChangesAsync(cancellationToken);
        return collection.ToResponse();
    }

    public async Task<CollectionResponse> EditAsync(
        long? institutionId, long publisherId, long id, CollectionRequest request, CancellationToken cancellationToken)
    {
        Collection collection = await FindOwnedAsync(institutionId, publisherId, id, cancellationToken);
        collection.Name = request.Name!;
        collection.Code = request.Code;
        await RequireUniqueAsync(collection, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return collection.ToResponse();
    }

    public async Task DeleteAsync(long? institutionId, long publisherId, long id, CancellationToken cancellationToken)
    {
        Collection collection = await FindOwnedAsync(institutionId, publisherId, id, cancellationToken);
        if (await db.Books.AnyAsync(book => book.CollectionId == id, cancellationToken))
        {
            throw new ConflictException("Collection has books and cannot be deleted");
        }
        db.Collections.Remove(collection);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task RequirePublisherAsync(long? institutionId, long publisherId, CancellationToken cancellationToken)
    {
        if (!await access.Visible(db.Publishers, institutionId).AnyAsync(publisher => publisher.Id == publisherId, cancellationToken))
        {
            throw new NotFoundException("Publisher not found");
        }
    }

    private async Task<Collection> FindOwnedAsync(long? institutionId, long publisherId, long id, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        return await access.Owned(db.Collections, institutionId)
            .FirstOrDefaultAsync(collection => collection.Id == id && collection.PublisherId == publisherId, cancellationToken)
            ?? throw new NotFoundException("Collection not found");
    }

    private async Task RequireUniqueAsync(Collection collection, CancellationToken cancellationToken)
    {
        IQueryable<Collection> others = access.Visible(db.Collections, collection.InstitutionId)
            .Where(other => other.PublisherId == collection.PublisherId && other.Id != collection.Id);
        if (await others.AnyAsync(other => other.Name == collection.Name, cancellationToken))
        {
            throw new ConflictException("Collection name already exists for this publisher");
        }
        if (collection.Code is not null && await others.AnyAsync(other => other.Code == collection.Code, cancellationToken))
        {
            throw new ConflictException("Collection code already exists for this publisher");
        }
    }
}
