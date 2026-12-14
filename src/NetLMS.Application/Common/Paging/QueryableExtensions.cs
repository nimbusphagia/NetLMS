using Microsoft.EntityFrameworkCore;

namespace NetLMS.Application.Common.Paging;

public static class QueryableExtensions
{
    // The listing's default order applies only when the client asks for none
    public static IQueryable<T> SortBy<T>(this IQueryable<T> query, PageRequest page, SortFields<T> fields, params string[] defaultSort)
    {
        return fields.Apply(query, page.Sort is { Length: > 0 } sort ? sort : defaultSort);
    }

    public static async Task<PagedResponse<T>> ToPageAsync<T>(this IQueryable<T> query, PageRequest page, CancellationToken cancellationToken)
    {
        long total = await query.LongCountAsync(cancellationToken);
        List<T> content = await query.Skip(page.Page * page.Size).Take(page.Size).ToListAsync(cancellationToken);
        return PagedResponse<T>.Create(content, page, total);
    }
}
