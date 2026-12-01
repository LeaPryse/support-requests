using Microsoft.EntityFrameworkCore;
using SupportRequests.Api.Contracts;
using SupportRequests.Api.Data;

namespace SupportRequests.Api.Services;

public interface ISupportRequestService
{
    /// <summary>Filtered, paged search ordered by SubmittedAt desc, Id asc.</summary>
    Task<PagedResult<SupportRequestDto>> SearchAsync(
        SearchFilters filters, int page, int pageSize, CancellationToken ct);
}

public sealed class SupportRequestService(AppDbContext db) : ISupportRequestService
{
    public async Task<PagedResult<SupportRequestDto>> SearchAsync(
        SearchFilters filters, int page, int pageSize, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, 100);

        var query = db.SupportRequests.AsNoTracking();

        if (filters.ApplicantType is { } applicantType)
        {
            query = query.Where(r => r.ApplicantType == applicantType);
        }

        if (filters.Field is { } field)
        {
            query = query.Where(r => r.Field == field);
        }

        if (filters.Status is { } status)
        {
            query = query.Where(r => r.Status == status);
        }

        if (filters.Year is { } year)
        {
            query = query.Where(r => r.Year == year);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(r => r.SubmittedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .SelectDto()
            .ToListAsync(ct);

        return new PagedResult<SupportRequestDto>(items, page, pageSize, totalCount);
    }
}
