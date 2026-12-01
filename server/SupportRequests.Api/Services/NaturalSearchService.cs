using SupportRequests.Api.Contracts;
using SupportRequests.Api.Infrastructure;
using SupportRequests.Api.Services.NaturalLanguage;

namespace SupportRequests.Api.Services;

public interface INaturalSearchService
{
    /// <summary>Parses the text into filters and, when something was recognized, returns page 1 of the results.</summary>
    Task<NaturalSearchResponse> SearchAsync(NaturalSearchRequest request, CancellationToken ct);
}

public sealed class NaturalSearchService(
    INaturalLanguageQueryParser parser,
    ISupportRequestService supportRequests,
    ILogger<NaturalSearchService> logger) : INaturalSearchService
{
    private const int FirstPage = 1;

    public async Task<NaturalSearchResponse> SearchAsync(NaturalSearchRequest request, CancellationToken ct)
    {
        var text = request.Text.Trim();
        var parsed = await parser.ParseAsync(text, ct);

        // Defensive: a provider must never yield a year the API would reject.
        var year = parsed.Year is { } y && SupportedYears.IsSupported(y) ? parsed.Year : null;
        var filters = new SearchFilters(parsed.ApplicantType, parsed.Field, parsed.Status, year);
        var recognized = filters != SearchFilters.Empty;

        logger.LogInformation(
            "Natural search via {Provider}: recognized={Recognized}, filters={Filters}, unrecognized={Hints}",
            parsed.Provider, recognized, filters, string.Join(' ', parsed.UnrecognizedHints));

        if (!recognized)
        {
            return new NaturalSearchResponse(
                SearchFilters.Empty, false, parsed.Provider, PagedResult<SupportRequestDto>.Empty(FirstPage, request.PageSize));
        }

        var results = await supportRequests.SearchAsync(filters, FirstPage, request.PageSize, ct);
        return new NaturalSearchResponse(filters, true, parsed.Provider, results);
    }
}
