namespace SupportRequests.Api.Contracts;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static PagedResult<T> Empty(int page, int pageSize) => new([], page, pageSize, 0);
}
