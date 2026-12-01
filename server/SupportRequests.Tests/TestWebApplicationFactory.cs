using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SupportRequests.Api.Data;

namespace SupportRequests.Tests;

/// <summary>
/// Boots the API against a private in-memory SQLite database, so tests never write
/// supportrequests.db into the repository. The connection stays open for the factory's
/// lifetime (an in-memory SQLite DB lives only as long as its connection).
/// </summary>
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    static TestWebApplicationFactory()
    {
        // Environment variables win over appsettings.json: force the offline keyword parser and make sure a
        // developer's real ANTHROPIC_API_KEY can never trigger a network call from the test run.
        // (An empty value removes the variable on Windows.)
        Environment.SetEnvironmentVariable("NaturalLanguage__Provider", "Keyword");
        Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", "");
    }

    public TestWebApplicationFactory() => _connection.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
