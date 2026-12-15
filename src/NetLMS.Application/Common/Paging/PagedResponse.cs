namespace NetLMS.Application.Common.Paging;

// The shape of Spring Data's PagedModel, which the client reads
public sealed record PagedResponse<T>(IReadOnlyList<T> Content, PageMetadata Page)
{
    public static PagedResponse<T> Create(IReadOnlyList<T> content, PageRequest request, long total)
    {
        int pages = (int)((total + request.Size - 1) / request.Size);
        return new(content, new PageMetadata(request.Size, request.Page, total, pages));
    }

    public PagedResponse<TResult> Map<TResult>(Func<T, TResult> map)
    {
        return new([.. Content.Select(map)], Page);
    }
}

public sealed record PageMetadata(int Size, int Number, long TotalElements, int TotalPages);
