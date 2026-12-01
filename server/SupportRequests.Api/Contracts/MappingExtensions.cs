using System.Linq.Expressions;
using SupportRequests.Api.Domain;

namespace SupportRequests.Api.Contracts;

/// <summary>Manual entity -> DTO mapping. The expressions are translatable by EF Core (SQL projection).</summary>
public static class MappingExtensions
{
    private static readonly Expression<Func<SupportRequest, SupportRequestDto>> SupportRequestProjection =
        r => new SupportRequestDto(
            r.Id,
            r.RequestNumber,
            r.OrganizationName,
            r.ApplicantType,
            r.Field,
            r.Status,
            r.Year,
            r.RequestedAmount,
            r.ApprovedAmount,
            r.SubmittedAt,
            r.Description);

    private static readonly Expression<Func<SavedQuery, SavedQueryDto>> SavedQueryProjection =
        q => new SavedQueryDto(
            q.Id,
            q.Name,
            new SearchFilters(q.ApplicantType, q.Field, q.Status, q.Year),
            q.FreeText,
            q.CreatedAt);

    private static readonly Func<SavedQuery, SavedQueryDto> SavedQueryMapper = SavedQueryProjection.Compile();

    public static IQueryable<SupportRequestDto> SelectDto(this IQueryable<SupportRequest> query) =>
        query.Select(SupportRequestProjection);

    public static IQueryable<SavedQueryDto> SelectDto(this IQueryable<SavedQuery> query) =>
        query.Select(SavedQueryProjection);

    public static SavedQueryDto ToDto(this SavedQuery entity) => SavedQueryMapper(entity);
}
