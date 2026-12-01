using Microsoft.Extensions.Caching.Memory;
using SupportRequests.Api.Contracts;
using SupportRequests.Api.Services;
using SupportRequests.Api.Services.NaturalLanguage;

namespace SupportRequests.Tests;

public class CachingQueryParserTests
{
    private sealed class CountingParser(string provider) : INaturalLanguageQueryParser
    {
        public int Calls { get; private set; }

        public Task<ParsedQuery> ParseAsync(string text, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(new ParsedQuery(null, null, null, 2024, [], provider));
        }
    }

    private static CachingQueryParser Create(INaturalLanguageQueryParser inner) =>
        new(inner, new MemoryCache(new MemoryCacheOptions { SizeLimit = 100 }), TimeSpan.FromMinutes(5));

    [Fact]
    public async Task SameNormalizedText_HitsInnerOnce()
    {
        var inner = new CountingParser("llm");
        var parser = Create(inner);

        await parser.ParseAsync("בקשות  ב-2024", CancellationToken.None);
        var second = await parser.ParseAsync("  בקשות ב-2024 \n", CancellationToken.None);
        await parser.ParseAsync("ABC", CancellationToken.None);
        await parser.ParseAsync("abc", CancellationToken.None);

        Assert.Equal(2, inner.Calls);
        Assert.Equal(2024, second.Year);
    }

    [Fact]
    public async Task DifferentText_HitsInnerAgain()
    {
        var inner = new CountingParser("llm");
        var parser = Create(inner);

        await parser.ParseAsync("one", CancellationToken.None);
        await parser.ParseAsync("two", CancellationToken.None);

        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task KeywordFallbackResult_IsNotCached()
    {
        var inner = new CountingParser("keyword");
        var parser = Create(inner);

        await parser.ParseAsync("one", CancellationToken.None);
        await parser.ParseAsync("one", CancellationToken.None);

        Assert.Equal(2, inner.Calls);
    }
}

public class CachedSupportRequestServiceTests
{
    private sealed class CountingService : ISupportRequestService
    {
        public int Calls { get; private set; }

        public Task<PagedResult<SupportRequestDto>> SearchAsync(
            SearchFilters filters, int page, int pageSize, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(PagedResult<SupportRequestDto>.Empty(page, pageSize));
        }
    }

    private static CachedSupportRequestService Create(CountingService inner, TimeSpan ttl) =>
        new(inner, new MemoryCache(new MemoryCacheOptions { SizeLimit = 100 }), ttl);

    [Fact]
    public async Task IdenticalCall_IsServedFromCache()
    {
        var inner = new CountingService();
        var service = Create(inner, TimeSpan.FromSeconds(60));

        await service.SearchAsync(SearchFilters.Empty, 1, 20, CancellationToken.None);
        await service.SearchAsync(SearchFilters.Empty, 1, 20, CancellationToken.None);

        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public async Task DifferentPageSizeOrFilter_ReachesInner()
    {
        var inner = new CountingService();
        var service = Create(inner, TimeSpan.FromSeconds(60));

        await service.SearchAsync(SearchFilters.Empty, 1, 20, CancellationToken.None);
        await service.SearchAsync(SearchFilters.Empty, 2, 20, CancellationToken.None);
        await service.SearchAsync(SearchFilters.Empty, 1, 10, CancellationToken.None);
        await service.SearchAsync(SearchFilters.Empty with { Year = 2024 }, 1, 20, CancellationToken.None);

        Assert.Equal(4, inner.Calls);
    }

    [Fact]
    public async Task ZeroTtl_DisablesCaching()
    {
        var inner = new CountingService();
        var service = Create(inner, TimeSpan.Zero);

        await service.SearchAsync(SearchFilters.Empty, 1, 20, CancellationToken.None);
        await service.SearchAsync(SearchFilters.Empty, 1, 20, CancellationToken.None);

        Assert.Equal(2, inner.Calls);
    }
}
