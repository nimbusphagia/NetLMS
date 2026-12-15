namespace NetLMS.Application.Common.Paging;

// Bound from ?page=&size=&sort= as Spring Data reads them: pages from 0, out-of-range values fall back.
// Actions name it pageable: a parameter named page would take ?page= as its prefix and miss the rest.
public sealed record PageRequest(int Page = 0, int Size = PageRequest.DefaultSize, string[]? Sort = null)
{
    public const int DefaultSize = 20;
    public const int MaxSize = 100;

    public int Page { get; } = Math.Max(Page, 0);

    public int Size { get; } = Size < 1 ? DefaultSize : Math.Min(Size, MaxSize);
}
