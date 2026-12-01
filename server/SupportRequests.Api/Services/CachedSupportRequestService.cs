using Microsoft.Extensions.Caching.Memory;
using SupportRequests.Api.Contracts;

namespace SupportRequests.Api.Services;

/// <summary>
/// Short-lived cache in front of <see cref="SupportRequestService"/>. Support requests are read-only through the
/// API (only the seeder writes), so no invalidation is needed - the TTL merely bounds staleness after a reseed.
/// A TTL of zero disables caching.
/// </summary>
public sealed class CachedSupportRequestService(
    ISupportRequestService inner, IMemoryCache cache, TimeSpan ttl) : ISupportRequestService
{
    public async Task<PagedResult<SupportRequestDto>> SearchAsync(
        SearchFilters filters, int page, int pageSize, CancellationToken ct)
    {
        if (ttl <= TimeSpan.Zero)
        {
            return await inner.SearchAsync(filters, page, pageSize, ct);
        }

        var key = $"search|{filters.ApplicantType}|{filters.Field}|{filters.Status}|{filters.Year}|{page}|{pageSize}";
        if (cache.TryGetValue(key, out PagedResult<SupportRequestDto>? cached) && cached is not null)
        {
            return cached;
        }

        // Invalid arguments throw inside the inner service and are therefore never cached.
        var result = await inner.SearchAsync(filters, page, pageSize, ct);
        cache.Set(key, result, new MemoryCacheEntryOptions { Size = 1, AbsoluteExpirationRelativeToNow = ttl });
        return result;
    }
}
