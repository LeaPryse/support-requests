using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SupportRequests.Api.Data;
using SupportRequests.Api.Domain;

namespace SupportRequests.Tests;

public sealed class SeedTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private AppDbContext _db = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(_db);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Seeding_IsIdempotent()
    {
        var requests = await _db.SupportRequests.CountAsync();
        var queries = await _db.SavedQueries.CountAsync();

        await DbSeeder.SeedAsync(_db);

        Assert.Equal(DbSeeder.TargetSupportRequestCount, requests);
        Assert.Equal(3, queries);
        Assert.Equal(requests, await _db.SupportRequests.CountAsync());
        Assert.Equal(queries, await _db.SavedQueries.CountAsync());
    }

    [Fact]
    public async Task Seeding_IsDeterministic()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var other = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await other.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(other);

        var first = await Snapshot(_db);
        var second = await Snapshot(other);

        Assert.Equal(first, second);

        static Task<List<string>> Snapshot(AppDbContext db) => db.SupportRequests
            .OrderBy(r => r.Id)
            .Select(r => r.RequestNumber + "|" + r.OrganizationName + "|" + r.Status + "|" + r.SubmittedAt)
            .ToListAsync();
    }

    [Fact]
    public async Task AllApplicantTypeFieldStatusCombinations_Exist()
    {
        var combos = await _db.SupportRequests
            .Select(r => new { r.ApplicantType, r.Field, r.Status })
            .Distinct()
            .ToListAsync();

        Assert.Equal(
            Enum.GetValues<ApplicantType>().Length * Enum.GetValues<SupportField>().Length * Enum.GetValues<RequestStatus>().Length,
            combos.Count);
        Assert.Equal(64, combos.Count);
    }

    [Fact]
    public async Task ApprovedAmount_IsSetOnlyForApprovedRequests()
    {
        var rows = await _db.SupportRequests.AsNoTracking().ToListAsync();

        Assert.All(rows, r =>
        {
            if (r.Status == RequestStatus.Approved)
            {
                Assert.NotNull(r.ApprovedAmount);
                Assert.InRange(r.ApprovedAmount!.Value, 1000m, r.RequestedAmount);
            }
            else
            {
                Assert.Null(r.ApprovedAmount);
            }
        });
    }

    [Fact]
    public async Task YearsAndSubmissionDates_AreWithin2023To2025()
    {
        var rows = await _db.SupportRequests.AsNoTracking().ToListAsync();

        Assert.All(rows, r =>
        {
            Assert.Contains(r.Year, DbSeeder.Years);
            Assert.Equal(r.Year, r.SubmittedAt.Year);
            Assert.StartsWith($"TR-{r.Year}-", r.RequestNumber);
        });
        Assert.Equal(DbSeeder.Years, rows.Select(r => r.Year).Distinct().Order().ToArray());
    }

    [Fact]
    public async Task RequestNumbers_AreUnique()
    {
        var numbers = await _db.SupportRequests.Select(r => r.RequestNumber).ToListAsync();

        Assert.Equal(numbers.Count, numbers.Distinct().Count());
    }

    [Fact]
    public async Task SavedQuery_CreatedAt_IsReadBackAsUtc()
    {
        _db.ChangeTracker.Clear();
        var queries = await _db.SavedQueries.AsNoTracking().ToListAsync();

        Assert.All(queries, q => Assert.Equal(DateTimeKind.Utc, q.CreatedAt.Kind));
    }
}
