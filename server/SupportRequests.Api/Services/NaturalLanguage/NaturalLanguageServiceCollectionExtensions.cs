using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace SupportRequests.Api.Services.NaturalLanguage;

public static class NaturalLanguageServiceCollectionExtensions
{
    public const string ProviderConfigKey = "NaturalLanguage:Provider";
    public const string MissingKeyMessage =
        "NaturalLanguage:Provider is 'Llm' but ANTHROPIC_API_KEY is not set; using the keyword parser instead. " +
        "Set the ANTHROPIC_API_KEY environment variable to enable the AI parser.";

    public const string KeywordsFileConfigKey = "NaturalLanguage:KeywordsFile";

    private const int ParseCacheMaxEntries = 1000;

    /// <summary>
    /// Registers the <see cref="INaturalLanguageQueryParser"/> selected by <c>NaturalLanguage:Provider</c>
    /// (<c>Keyword</c> | <c>Llm</c>, case-insensitive). Unknown or missing values fail fast at startup.
    /// <c>Llm</c> without an <c>ANTHROPIC_API_KEY</c> degrades to the keyword parser with a startup warning,
    /// so the project always works offline.
    /// </summary>
    public static IServiceCollection AddNaturalLanguageParser(
        this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration[ProviderConfigKey];
        var normalized = provider?.Trim().ToLowerInvariant();
        if (normalized is KeywordQueryParser.ProviderId or LlmQueryParser.ProviderId)
        {
            // Eager: a missing or invalid dictionary file stops the startup right here.
            services.AddSingleton(KeywordDictionaryLoader.Load(ResolveKeywordsPath(configuration)));
        }

        switch (normalized)
        {
            case KeywordQueryParser.ProviderId:
                services.AddSingleton<INaturalLanguageQueryParser, KeywordQueryParser>();
                break;

            case LlmQueryParser.ProviderId:
                if (string.IsNullOrWhiteSpace(configuration[AnthropicClaudeJsonClient.ApiKeyConfigKey]))
                {
                    services.AddSingleton<INaturalLanguageQueryParser, KeywordQueryParser>();
                    services.AddHostedService<MissingKeyWarning>();
                    break;
                }

                services.Configure<LlmOptions>(configuration.GetSection(LlmOptions.SectionName));
                services.AddSingleton<KeywordQueryParser>();
                services.AddSingleton<IClaudeJsonClient, AnthropicClaudeJsonClient>();
                services.AddSingleton<LlmQueryParser>();
                services.AddSingleton<INaturalLanguageQueryParser>(sp =>
                {
                    var minutes = sp.GetRequiredService<IOptions<LlmOptions>>().Value.CacheMinutes;
                    var cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = ParseCacheMaxEntries });
                    return new CachingQueryParser(
                        sp.GetRequiredService<LlmQueryParser>(), cache, TimeSpan.FromMinutes(Math.Max(0, minutes)));
                });
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown natural-language provider '{provider}' in configuration key '{ProviderConfigKey}'. " +
                    "Supported values: Keyword, Llm.");
        }

        return services;
    }

    /// <summary>
    /// <c>NaturalLanguage:KeywordsFile</c>: an absolute path, or relative to the current directory; when unset,
    /// <c>Keywords/keywords.he.json</c> next to the application binaries.
    /// </summary>
    private static string ResolveKeywordsPath(IConfiguration configuration)
    {
        var configured = configuration[KeywordsFileConfigKey];
        return string.IsNullOrWhiteSpace(configured)
            ? KeywordDictionaryLoader.DefaultPath()
            : Path.GetFullPath(configured.Trim());
    }

    /// <summary>Logs the "no API key" warning once, when the host starts.</summary>
    private sealed class MissingKeyWarning(ILogger<MissingKeyWarning> logger) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            logger.LogWarning("{Message}", MissingKeyMessage);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
