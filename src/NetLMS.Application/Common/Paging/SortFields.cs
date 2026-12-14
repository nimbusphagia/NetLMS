using System.Linq.Expressions;
using NetLMS.Application.Common.Errors;

namespace NetLMS.Application.Common.Paging;

// The fields a listing sorts by, under the names the client sends; any other name is a 400, as in Spring
public sealed class SortFields<T>
{
    private readonly Dictionary<string, Func<IQueryable<T>, bool, bool, IQueryable<T>>> _fields = [];

    public SortFields<T> Add<TKey>(string name, Expression<Func<T, TKey>> key)
    {
        _fields[name] = (query, descending, then) => (then, descending) switch
        {
            (false, false) => query.OrderBy(key),
            (false, true) => query.OrderByDescending(key),
            (true, false) => ((IOrderedQueryable<T>)query).ThenBy(key),
            (true, true) => ((IOrderedQueryable<T>)query).ThenByDescending(key),
        };
        return this;
    }

    // Each value is "field" or "field,asc|desc"; "a,b,desc" sorts both fields descending
    internal IQueryable<T> Apply(IQueryable<T> query, IEnumerable<string> sort)
    {
        bool then = false;
        foreach (string value in sort)
        {
            List<string> parts = [.. value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
            bool descending = false;
            if (parts.Count > 1 && parts[^1].ToLowerInvariant() is "asc" or "desc")
            {
                descending = parts[^1].Equals("desc", StringComparison.OrdinalIgnoreCase);
                parts.RemoveAt(parts.Count - 1);
            }
            foreach (string name in parts)
            {
                if (!_fields.TryGetValue(name, out var order))
                {
                    throw new BadRequestException("Invalid sort property");
                }
                query = order(query, descending, then);
                then = true;
            }
        }
        return query;
    }
}
