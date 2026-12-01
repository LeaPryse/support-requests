using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SupportRequests.Api.Contracts;
using SupportRequests.Api.Data;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Infrastructure;

namespace SupportRequests.Api.Services;

public interface ISavedQueryService
{
    /// <summary>All saved queries, newest first (Id desc).</summary>
    Task<IReadOnlyList<SavedQueryDto>> ListAsync(CancellationToken ct);

    /// <summary>Creates a saved query. Throws <see cref="ConflictException"/> when the trimmed name exists.</summary>
    Task<SavedQueryDto> CreateAsync(CreateSavedQueryRequest request, CancellationToken ct);

    /// <summary>Deletes a saved query. Throws <see cref="NotFoundException"/> when it does not exist.</summary>
    Task DeleteAsync(int id, CancellationToken ct);
}

public sealed class SavedQueryService(AppDbContext db, TimeProvider timeProvider) : ISavedQueryService
{
    private const int SqliteConstraintErrorCode = 19;

    public async Task<IReadOnlyList<SavedQueryDto>> ListAsync(CancellationToken ct) =>
        await db.SavedQueries
            .AsNoTracking()
            .OrderByDescending(q => q.Id)
            .SelectDto()
            .ToListAsync(ct);

    public async Task<SavedQueryDto> CreateAsync(CreateSavedQueryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        var filters = request.Filters ?? SearchFilters.Empty;
        var freeText = string.IsNullOrWhiteSpace(request.FreeText) ? null : request.FreeText.Trim();

        if (await db.SavedQueries.AnyAsync(q => q.Name == name, ct))
        {
            throw DuplicateName(name);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var entity = new SavedQuery
        {
            Name = name,
            ApplicantType = filters.ApplicantType,
            Field = filters.Field,
            Status = filters.Status,
            Year = filters.Year,
            FreeText = freeText,
            // Whole seconds keep the JSON value short and identical before/after a DB round trip.
            CreatedAt = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc),
        };

        db.SavedQueries.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintErrorCode })
        {
            // Race: another request inserted the same name between the check and the insert
            // (unique index on SavedQueries.Name).
            db.Entry(entity).State = EntityState.Detached;
            throw DuplicateName(name, ex);
        }

        return entity.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var deleted = await db.SavedQueries.Where(q => q.Id == id).ExecuteDeleteAsync(ct);
        if (deleted == 0)
        {
            throw new NotFoundException($"השאילתה השמורה ({id}) לא נמצאה - ייתכן שכבר נמחקה.");
        }
    }

    private static ConflictException DuplicateName(string name, Exception? inner = null) =>
        new($"כבר קיימת שאילתה שמורה בשם '{name}'.", inner);
}
