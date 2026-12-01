using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SupportRequests.Api.Data;

namespace SupportRequests.Tests;

public class SmokeTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public SmokeTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task SwaggerDocument_IsServedInDevelopment()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void Startup_CreatesAndSeedsDatabase()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(DbSeeder.TargetSupportRequestCount, db.SupportRequests.Count());
        Assert.Equal(3, db.SavedQueries.Count());
    }
}
