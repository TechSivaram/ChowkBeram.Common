namespace ChowkBeram.Common.Core.Primitives;

public sealed record PageRequest
{
    public PageRequest(int page = 1, int pageSize = 50)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, 500);
        long offset = (long)(page - 1) * pageSize;
        if (offset > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(page), "Page offset exceeds Int32.MaxValue.");

        Skip = (int)offset;
        Page = page;
        PageSize = pageSize;
    }

    public int Page { get; }
    public int PageSize { get; }
    public int Skip { get; }
}

/// <summary>A complete page from a single result set. An empty set has an empty first page.</summary>
public sealed record PageResult<T>
{
    public PageResult(IReadOnlyList<T> items, int page, int pageSize, long totalCount)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegative(totalCount);
        var request = new PageRequest(page, pageSize);
        if (page > 1 && request.Skip >= totalCount)
            throw new ArgumentOutOfRangeException(nameof(page), "Page is beyond the result set.");

        var snapshot = items.ToArray();
        if (snapshot.Length != Math.Min(pageSize, totalCount - request.Skip))
            throw new ArgumentException("Item count must match the requested page and total count.", nameof(items));

        Items = Array.AsReadOnly(snapshot);
        Page = page;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    public IReadOnlyList<T> Items { get; }
    public int Page { get; }
    public int PageSize { get; }
    public long TotalCount { get; }
    public long TotalPages => TotalCount == 0 ? 0 : 1 + (TotalCount - 1) / PageSize;
}
