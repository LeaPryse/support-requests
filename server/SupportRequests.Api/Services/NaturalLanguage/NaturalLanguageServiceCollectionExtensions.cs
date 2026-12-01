namespace SupportRequests.Api.Services.NaturalLanguage;

public static class NaturalLanguageServiceCollectionExtensions
{
    public const string ProviderConfigKey = "NaturalLanguage:Provider";

    /// <summary>
    /// Registers the <see cref="INaturalLanguageQueryParser"/> selected by <c>NaturalLanguage:Provider</c>.
    /// Adding a provider = one new class + one case here. Unknown or missing values fail fast at startup.
    /// </summary>
    public static IServiceCollection AddNaturalLanguageParser(
        this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration[ProviderConfigKey];

        switch (provider?.Trim().ToLowerInvariant())
        {
            case KeywordQueryParser.ProviderId:
                services.AddSingleton<INaturalLanguageQueryParser, KeywordQueryParser>();
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown natural-language provider '{provider}' in configuration key '{ProviderConfigKey}'. " +
                    "Supported values: Keyword.");
        }

        return services;
    }
}
