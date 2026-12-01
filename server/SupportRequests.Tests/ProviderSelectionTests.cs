using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SupportRequests.Api.Services.NaturalLanguage;

namespace SupportRequests.Tests;

public class ProviderSelectionTests
{
    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(Entries);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(List<(LogLevel, string)> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) => entries.Add((logLevel, formatter(state, exception)));
        }
    }

    private static ServiceProvider Build(Dictionary<string, string?> settings, CapturingLoggerProvider? logs = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(TimeProvider.System);
        services.AddLogging(b =>
        {
            if (logs is not null)
            {
                b.AddProvider(logs);
            }
        });
        services.AddNaturalLanguageParser(configuration);
        return services.BuildServiceProvider();
    }

    [Theory]
    [InlineData("Keyword")]
    [InlineData("keyword")]
    public void Keyword_RegistersKeywordParser(string value)
    {
        using var sp = Build(new() { ["NaturalLanguage:Provider"] = value });

        Assert.IsType<KeywordQueryParser>(sp.GetRequiredService<INaturalLanguageQueryParser>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task LlmWithoutKey_UsesKeywordParser_AndLogsWarning(string? key)
    {
        var logs = new CapturingLoggerProvider();
        using var sp = Build(new() { ["NaturalLanguage:Provider"] = "Llm", ["ANTHROPIC_API_KEY"] = key }, logs);

        foreach (var hosted in sp.GetServices<IHostedService>())
        {
            await hosted.StartAsync(CancellationToken.None);
        }

        Assert.IsType<KeywordQueryParser>(sp.GetRequiredService<INaturalLanguageQueryParser>());
        var warning = Assert.Single(logs.Entries, e => e.Level == LogLevel.Warning);
        Assert.Contains("ANTHROPIC_API_KEY", warning.Message);
    }

    [Fact]
    public void LlmWithKey_RegistersCachingLlmChain_WithoutCallingTheNetwork()
    {
        using var sp = Build(new() { ["NaturalLanguage:Provider"] = "llm", ["ANTHROPIC_API_KEY"] = "test-key-not-real" });

        Assert.IsType<CachingQueryParser>(sp.GetRequiredService<INaturalLanguageQueryParser>());
        Assert.IsType<AnthropicClaudeJsonClient>(sp.GetRequiredService<IClaudeJsonClient>());
        Assert.NotNull(sp.GetRequiredService<LlmQueryParser>());
    }

    [Theory]
    [InlineData("Mock")]
    [InlineData("")]
    [InlineData(null)]
    public void UnknownOrMissing_FailsFast(string? value)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Build(new() { ["NaturalLanguage:Provider"] = value }));

        Assert.Contains("Keyword, Llm", ex.Message);
    }

    [Theory]
    [InlineData("Keyword")]
    [InlineData("Llm")]
    public void MissingKeywordsFile_FailsFast_NamingThePath(string provider)
    {
        var path = Path.Combine(Path.GetTempPath(), "does-not-exist-keywords.json");

        var ex = Assert.Throws<InvalidOperationException>(() => Build(new()
        {
            ["NaturalLanguage:Provider"] = provider,
            ["NaturalLanguage:KeywordsFile"] = path,
        }));

        Assert.Contains(path, ex.Message);
    }

    [Theory]
    [InlineData("Keyword")]
    [InlineData("Llm")]
    public void InvalidKeywordsFile_FailsFast_WithPathAndProblem(string provider)
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, File.ReadAllText(KeywordDictionaryLoader.DefaultPath())
                .Replace("\"NonProfit\"", "\"NonProfitt\""));

            var ex = Assert.Throws<InvalidOperationException>(() => Build(new()
            {
                ["NaturalLanguage:Provider"] = provider,
                ["NaturalLanguage:KeywordsFile"] = file,
            }));

            Assert.Contains(file, ex.Message);
            Assert.Contains("NonProfitt", ex.Message);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void KeywordsFile_Override_IsUsed()
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, File.ReadAllText(KeywordDictionaryLoader.DefaultPath())
                .Replace("\"עמותה\"", "\"עמותה\", \"שגרירות\""));
            using var sp = Build(new() { ["NaturalLanguage:Provider"] = "Keyword", ["NaturalLanguage:KeywordsFile"] = file });

            Assert.True(sp.GetRequiredService<KeywordDictionary>().TryGetWord("שגרירות", out _));
        }
        finally
        {
            File.Delete(file);
        }
    }
}
