using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed class TagService(IAppDbContext db, CatalogAccess access)
{
    private static readonly SortFields<Tag> Sort = new SortFields<Tag>()
        .Add("id", tag => tag.Id)
        .Add("name", tag => tag.Name);

    public Task<PagedResponse<TagResponse>> FindAllAsync(
        long? institutionId, CatalogScope scope, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        search = search.TrimToNull();
        return access.In(db.Tags, institutionId, scope)
            .Where(tag => search == null || tag.Name.Contains(search))
            .SortBy(page, Sort, "id")
            .Select(tag => tag.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<TagResponse> CreateAsync(long? institutionId, TagRequest request, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        Tag tag = new() { OrganizationId = access.OrganizationId, InstitutionId = institutionId, Name = request.Name! };
        await RequireUniqueAsync(tag, cancellationToken);
        db.Tags.Add(tag);
        await db.SaveChangesAsync(cancellationToken);
        return tag.ToResponse();
    }

    public async Task<TagResponse> EditAsync(long? institutionId, long id, TagRequest request, CancellationToken cancellationToken)
    {
        Tag tag = await FindOwnedAsync(institutionId, id, cancellationToken);
        tag.Name = request.Name!;
        await RequireUniqueAsync(tag, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return tag.ToResponse();
    }

    public async Task DeleteAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        Tag tag = await FindOwnedAsync(institutionId, id, cancellationToken);
        if (await db.Books.AnyAsync(book => book.Tags.Any(other => other.Id == id), cancellationToken))
        {
            throw new ConflictException("Tag has books and cannot be deleted");
        }
        db.Tags.Remove(tag);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Tag> FindOwnedAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        return await access.Owned(db.Tags, institutionId).FirstOrDefaultAsync(tag => tag.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tag not found");
    }

    private async Task RequireUniqueAsync(Tag tag, CancellationToken cancellationToken)
    {
        bool taken = await access.Visible(db.Tags, tag.InstitutionId).AnyAsync(
            other => other.Name == tag.Name && other.Id != tag.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException("Tag name already exists");
        }
    }
}
