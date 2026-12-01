namespace SupportRequests.Api.Contracts;

/// <summary>An enum option: English name as <c>Value</c>, Hebrew display label as <c>Label</c>.</summary>
public sealed record LookupOption(string Value, string Label);

public sealed record LookupsDto(
    IReadOnlyList<LookupOption> ApplicantTypes,
    IReadOnlyList<LookupOption> Fields,
    IReadOnlyList<LookupOption> Statuses,
    IReadOnlyList<int> Years);
