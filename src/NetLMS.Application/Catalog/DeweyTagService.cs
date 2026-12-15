using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed class DeweyTagService(IAppDbContext db)
{
    private static readonly SortFields<DeweyTag> Sort = new SortFields<DeweyTag>()
        .Add("id", tag => tag.Id)
        .Add("code", tag => tag.Code)
        .Add("name", tag => tag.Name);

    public Task<PagedResponse<DeweyTagResponse>> FindAllAsync(string? search, PageRequest page, CancellationToken cancellationToken)
    {
        search = search.TrimToNull();
        return db.DeweyTags
            .Where(tag => search == null || tag.Code.Contains(search) || tag.Name!.Contains(search))
            .SortBy(page, Sort, "id")
            .Select(tag => tag.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<DeweyTagResponse> FindOneAsync(long id, CancellationToken cancellationToken)
    {
        DeweyTag tag = await db.DeweyTags.FindAsync([id], cancellationToken) ?? throw new NotFoundException("Dewey tag not found");
        return tag.ToResponse();
    }
}
