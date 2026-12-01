using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportRequests.Api.Data;
using SupportRequests.Api.Domain;

namespace SupportRequests.Tests;

public class ApiTests : IClassFixture<TestWebApplicationFactory>
{
    private const string ProblemJson = "application/problem+json";

    private readonly TestWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ApiTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ---------- lookups ----------

    [Fact]
    public async Task Lookups_ReturnEnumOptionsInDeclarationOrderWithHebrewLabels()
    {
        using var json = await GetJson("/api/lookups");
        var root = json.RootElement;

        Assert.Equal(
            [("NonProfit", "עמותה"), ("LocalAuthority", "רשות מקומית"), ("Association", "אגודה"), ("CulturalInstitution", "מוסד תרבות")],
            Options(root, "applicantTypes"));
        Assert.Equal(
            [("Culture", "תרבות"), ("Sport", "ספורט"), ("Museums", "מוזיאונים"), ("Libraries", "ספריות")],
            Options(root, "fields"));
        Assert.Equal(
            [("Submitted", "הוגשה"), ("InReview", "בבדיקה"), ("Approved", "אושרה"), ("Rejected", "נדחתה")],
            Options(root, "statuses"));
        Assert.Equal([2023, 2024, 2025], root.GetProperty("years").EnumerateArray().Select(y => y.GetInt32()));

        static List<(string, string)> Options(JsonElement root, string name) => root.GetProperty(name)
            .EnumerateArray()
            .Select(o => (o.GetProperty("value").GetString()!, o.GetProperty("label").GetString()!))
            .ToList();
    }

    // ---------- support requests: filtering ----------

    [Theory]
    [InlineData("applicantType=LocalAuthority", "applicantType", "LocalAuthority")]
    [InlineData("applicantType=culturalinstitution", "applicantType", "CulturalInstitution")]
    [InlineData("field=Museums", "field", "Museums")]
    [InlineData("status=approved", "status", "Approved")]
    [InlineData("status=InReview", "status", "InReview")]
    [InlineData("year=2024", "year", "2024")]
    public async Task SupportRequests_FilterBySingleFilter(string query, string property, string expected)
    {
        using var json = await GetJson($"/api/support-requests?{query}&pageSize=100");
        var root = json.RootElement;

        var expectedCount = await CountInDb(r =>
            property == "applicantType" ? r.ApplicantType.ToString() == expected
            : property == "field" ? r.Field.ToString() == expected
            : property == "status" ? r.Status.ToString() == expected
            : r.Year.ToString() == expected);

        Assert.True(expectedCount > 0);
        Assert.Equal(expectedCount, root.GetProperty("totalCount").GetInt32());
        var items = root.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(Math.Min(expectedCount, 100), items.Count);
        Assert.All(items, item =>
        {
            var value = item.GetProperty(property);
            Assert.Equal(expected, value.ValueKind == JsonValueKind.Number ? value.GetInt32().ToString() : value.GetString());
        });
    }

    [Fact]
    public async Task SupportRequests_CombinedFilters()
    {
        using var json = await GetJson("/api/support-requests?field=Sport&status=Approved&year=2025&applicantType=NonProfit");
        var root = json.RootElement;

        var expected = await CountInDb(r =>
            r.Field == SupportField.Sport && r.Status == RequestStatus.Approved && r.Year == 2025 &&
            r.ApplicantType == ApplicantType.NonProfit);

        Assert.Equal(expected, root.GetProperty("totalCount").GetInt32());
        Assert.All(root.GetProperty("items").EnumerateArray(), item =>
        {
            Assert.Equal("Sport", item.GetProperty("field").GetString());
            Assert.Equal("Approved", item.GetProperty("status").GetString());
            Assert.Equal(2025, item.GetProperty("year").GetInt32());
            Assert.Equal("NonProfit", item.GetProperty("applicantType").GetString());
            Assert.Equal(JsonValueKind.Number, item.GetProperty("approvedAmount").ValueKind);
        });
    }

    // ---------- support requests: paging + ordering ----------

    [Fact]
    public async Task SupportRequests_DefaultPaging_IsPage1Size20()
    {
        using var json = await GetJson("/api/support-requests");
        var root = json.RootElement;

        Assert.Equal(1, root.GetProperty("page").GetInt32());
        Assert.Equal(20, root.GetProperty("pageSize").GetInt32());
        Assert.Equal(DbSeeder.TargetSupportRequestCount, root.GetProperty("totalCount").GetInt32());
        Assert.Equal(20, root.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task SupportRequests_Paging_ReturnsRequestedPageInDeterministicOrder()
    {
        using var json = await GetJson("/api/support-requests?page=3&pageSize=7");
        var root = json.RootElement;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var expectedIds = (await db.SupportRequests.AsNoTracking().ToListAsync())
            .OrderByDescending(r => r.SubmittedAt).ThenBy(r => r.Id)
            .Skip(14).Take(7).Select(r => r.Id).ToList();

        Assert.Equal(3, root.GetProperty("page").GetInt32());
        Assert.Equal(7, root.GetProperty("pageSize").GetInt32());
        Assert.Equal(DbSeeder.TargetSupportRequestCount, root.GetProperty("totalCount").GetInt32());
        Assert.Equal(expectedIds, root.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task SupportRequests_PageBeyondLast_IsEmptyWithRealTotal()
    {
        using var json = await GetJson("/api/support-requests?page=1000&pageSize=100");
        var root = json.RootElement;

        Assert.Equal(0, root.GetProperty("items").GetArrayLength());
        Assert.Equal(DbSeeder.TargetSupportRequestCount, root.GetProperty("totalCount").GetInt32());
    }

    // ---------- support requests: validation ----------

    [Theory]
    [InlineData("status=Foo", "status")]
    [InlineData("status=1", "status")]
    [InlineData("applicantType=NonProfit,LocalAuthority", "applicantType")]
    [InlineData("field=Football", "field")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("page=0", "page")]
    [InlineData("year=2019", "year")]
    [InlineData("year=abc", "year")]
    public async Task SupportRequests_InvalidQuery_Returns400ValidationProblem(string query, string errorKey)
    {
        var response = await _client.GetAsync($"/api/support-requests?{query}");

        await AssertValidationProblem(response, errorKey);
    }

    // ---------- JSON format ----------

    [Fact]
    public async Task Json_UsesStringEnumsDateOnlyAndExplicitNulls()
    {
        using var json = await GetJson("/api/support-requests?pageSize=100");

        foreach (var item in json.RootElement.GetProperty("items").EnumerateArray())
        {
            Assert.Equal(JsonValueKind.String, item.GetProperty("applicantType").ValueKind);
            Assert.Equal(JsonValueKind.String, item.GetProperty("field").ValueKind);
            Assert.Equal(JsonValueKind.String, item.GetProperty("status").ValueKind);
            Assert.Matches(new Regex(@"^\d{4}-\d{2}-\d{2}$"), item.GetProperty("submittedAt").GetString()!);
            Assert.Equal(JsonValueKind.Number, item.GetProperty("requestedAmount").ValueKind);
            Assert.True(item.TryGetProperty("description", out _));
            var approved = item.GetProperty("approvedAmount");
            Assert.Equal(
                item.GetProperty("status").GetString() == "Approved" ? JsonValueKind.Number : JsonValueKind.Null,
                approved.ValueKind);
        }
    }

    // ---------- natural search ----------

    [Fact]
    public async Task NaturalSearch_Recognized_ReturnsFiltersAndFirstPage()
    {
        var response = await _client.PostAsJsonAsync("/api/search/natural",
            new { text = "הצג בקשות שאושרו לעמותות בספורט ב-2025", pageSize = 5 });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        var filters = root.GetProperty("filters");
        Assert.Equal("NonProfit", filters.GetProperty("applicantType").GetString());
        Assert.Equal("Sport", filters.GetProperty("field").GetString());
        Assert.Equal("Approved", filters.GetProperty("status").GetString());
        Assert.Equal(2025, filters.GetProperty("year").GetInt32());
        Assert.True(root.GetProperty("recognized").GetBoolean());
        Assert.Equal("keyword", root.GetProperty("provider").GetString());

        var expected = await CountInDb(r =>
            r.ApplicantType == ApplicantType.NonProfit && r.Field == SupportField.Sport &&
            r.Status == RequestStatus.Approved && r.Year == 2025);
        var results = root.GetProperty("results");
        Assert.Equal(1, results.GetProperty("page").GetInt32());
        Assert.Equal(5, results.GetProperty("pageSize").GetInt32());
        Assert.Equal(expected, results.GetProperty("totalCount").GetInt32());
        Assert.Equal(Math.Min(expected, 5), results.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task NaturalSearch_Partial_RunsSearchWithRecognizedFiltersOnly()
    {
        var response = await _client.PostAsJsonAsync("/api/search/natural", new { text = "ספריות בבדיקה בבקשה" });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        Assert.True(root.GetProperty("recognized").GetBoolean());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("filters").GetProperty("applicantType").ValueKind);
        Assert.Equal(JsonValueKind.Null, root.GetProperty("filters").GetProperty("year").ValueKind);
        Assert.Equal(20, root.GetProperty("results").GetProperty("pageSize").GetInt32());
        Assert.Equal(
            await CountInDb(r => r.Field == SupportField.Libraries && r.Status == RequestStatus.InReview),
            root.GetProperty("results").GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task NaturalSearch_Unrecognized_Returns200WithNullFiltersAndEmptyPage()
    {
        var response = await _client.PostAsJsonAsync("/api/search/natural", new { text = "שלום עולם", pageSize = 10 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        Assert.False(root.GetProperty("recognized").GetBoolean());
        Assert.Equal("keyword", root.GetProperty("provider").GetString());
        foreach (var name in new[] { "applicantType", "field", "status", "year" })
        {
            Assert.Equal(JsonValueKind.Null, root.GetProperty("filters").GetProperty(name).ValueKind);
        }

        var results = root.GetProperty("results");
        Assert.Equal(0, results.GetProperty("items").GetArrayLength());
        Assert.Equal(1, results.GetProperty("page").GetInt32());
        Assert.Equal(10, results.GetProperty("pageSize").GetInt32());
        Assert.Equal(0, results.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("{}", "Text")]
    [InlineData("{\"text\":null}", "Text")]
    [InlineData("{\"text\":\"  א  \"}", "Text")]
    [InlineData("{\"text\":\"ספורט\",\"pageSize\":0}", "PageSize")]
    [InlineData("{\"text\":\"ספורט\",\"pageSize\":101}", "PageSize")]
    [InlineData("{\"text\":", null)]
    public async Task NaturalSearch_InvalidBody_Returns400(string body, string? errorKey)
    {
        var response = await _client.PostAsync("/api/search/natural",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        await AssertValidationProblem(response, errorKey);
    }

    [Fact]
    public async Task NaturalSearch_TextOver500Chars_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/search/natural", new { text = new string('א', 501) });

        await AssertValidationProblem(response, "Text");
    }

    // ---------- saved queries ----------

    [Fact]
    public async Task SavedQueries_List_IsNewestFirst()
    {
        using var json = await GetJson("/api/saved-queries");
        var ids = json.RootElement.EnumerateArray().Select(q => q.GetProperty("id").GetInt32()).ToList();

        Assert.True(ids.Count >= 3);
        Assert.Equal(ids.OrderByDescending(i => i), ids);
        var seeded = json.RootElement.EnumerateArray()
            .Single(q => q.GetProperty("name").GetString() == "עמותות ספורט שאושרו 2025");
        Assert.Equal("2026-12-01T10:00:00Z", seeded.GetProperty("createdAt").GetString());
        Assert.Equal("Sport", seeded.GetProperty("filters").GetProperty("field").GetString());
    }

    [Fact]
    public async Task SavedQueries_Create_Duplicate_Delete_Lifecycle()
    {
        var name = $"שאילתה {Guid.NewGuid():N}";

        // Create: 201 + Location + trimmed name + whitespace freeText stored as null.
        var create = await _client.PostAsJsonAsync("/api/saved-queries", new
        {
            name = $"  {name}  ",
            filters = new { applicantType = "Association", field = (string?)null, status = "Rejected", year = 2024 },
            freeText = "   ",
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetInt32();
        Assert.Equal($"/api/saved-queries/{id}", create.Headers.Location?.OriginalString);
        Assert.Equal(name, created.RootElement.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, created.RootElement.GetProperty("freeText").ValueKind);
        var filters = created.RootElement.GetProperty("filters");
        Assert.Equal("Association", filters.GetProperty("applicantType").GetString());
        Assert.Equal(JsonValueKind.Null, filters.GetProperty("field").ValueKind);
        Assert.Equal("Rejected", filters.GetProperty("status").GetString());
        Assert.Equal(2024, filters.GetProperty("year").GetInt32());
        Assert.Matches(new Regex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$"), created.RootElement.GetProperty("createdAt").GetString()!);

        // Newest first in the list.
        using (var list = await GetJson("/api/saved-queries"))
        {
            Assert.Equal(id, list.RootElement[0].GetProperty("id").GetInt32());
        }

        // Duplicate (after trimming) -> 409 ProblemDetails with detail.
        var duplicate = await _client.PostAsJsonAsync("/api/saved-queries", new { name = name + " ", filters = new { } });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(ProblemJson, duplicate.Content.Headers.ContentType?.MediaType);
        using (var problem = JsonDocument.Parse(await duplicate.Content.ReadAsStringAsync()))
        {
            Assert.Equal(409, problem.RootElement.GetProperty("status").GetInt32());
            Assert.Equal("Conflict", problem.RootElement.GetProperty("title").GetString());
            Assert.Contains(name, problem.RootElement.GetProperty("detail").GetString());
        }

        // Delete -> 204, again -> 404.
        var delete = await _client.DeleteAsync($"/api/saved-queries/{id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var deleteAgain = await _client.DeleteAsync($"/api/saved-queries/{id}");
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
        Assert.Equal(ProblemJson, deleteAgain.Content.Headers.ContentType?.MediaType);
        using var notFound = JsonDocument.Parse(await deleteAgain.Content.ReadAsStringAsync());
        Assert.Equal("Not Found", notFound.RootElement.GetProperty("title").GetString());
        Assert.Equal($"השאילתה השמורה ({id}) לא נמצאה - ייתכן שכבר נמחקה.", notFound.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task SavedQueries_Create_AllFiltersNull_IsAllowed_AndFreeTextIsKept()
    {
        var name = $"הכל {Guid.NewGuid():N}";
        var response = await _client.PostAsJsonAsync("/api/saved-queries",
            new { name, filters = new { }, freeText = "הצג הכל" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("הצג הכל", json.RootElement.GetProperty("freeText").GetString());
        foreach (var filter in new[] { "applicantType", "field", "status", "year" })
        {
            Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("filters").GetProperty(filter).ValueKind);
        }
    }

    [Fact]
    public async Task SavedQueries_DeleteMissing_Returns404()
    {
        var response = await _client.DeleteAsync("/api/saved-queries/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task SavedQueries_DeleteNonIntId_Returns404()
    {
        var response = await _client.DeleteAsync("/api/saved-queries/abc");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("{\"name\":\"   \",\"filters\":{}}", "Name")]
    [InlineData("{\"filters\":{}}", "Name")]
    [InlineData("{\"name\":\"x\"}", "Filters")]
    [InlineData("{\"name\":\"x\",\"filters\":{\"year\":2019}}", "Filters.Year")]
    [InlineData("{\"name\":\"x\",\"filters\":{\"status\":\"Done\"}}", null)]
    [InlineData("{\"name\":\"x\",\"filters\":{\"status\":2}}", null)]
    public async Task SavedQueries_InvalidBody_Returns400(string body, string? errorKey)
    {
        var response = await _client.PostAsync("/api/saved-queries",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        await AssertValidationProblem(response, errorKey);
    }

    [Fact]
    public async Task SavedQueries_NameOver100OrFreeTextOver500_Returns400()
    {
        var longName = await _client.PostAsJsonAsync("/api/saved-queries",
            new { name = new string('א', 101), filters = new { } });
        var longText = await _client.PostAsJsonAsync("/api/saved-queries",
            new { name = "x", filters = new { }, freeText = new string('א', 501) });

        await AssertValidationProblem(longName, "Name");
        await AssertValidationProblem(longText, "FreeText");
    }

    // ---------- helpers ----------

    private async Task<JsonDocument> GetJson(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<int> CountInDb(Func<SupportRequest, bool> predicate)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await db.SupportRequests.AsNoTracking().ToListAsync()).Count(predicate);
    }

    private static async Task AssertValidationProblem(HttpResponseMessage response, string? errorKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("One or more validation errors occurred.", json.RootElement.GetProperty("title").GetString());
        var errors = json.RootElement.GetProperty("errors");
        if (errorKey is not null)
        {
            Assert.True(
                errors.EnumerateObject().Any(e => string.Equals(e.Name, errorKey, StringComparison.OrdinalIgnoreCase)),
                $"Expected an error for '{errorKey}', got: {errors}");
        }
    }
}
