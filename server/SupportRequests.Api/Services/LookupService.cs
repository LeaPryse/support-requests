using SupportRequests.Api.Contracts;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Infrastructure;

namespace SupportRequests.Api.Services;

public interface ILookupService
{
    LookupsDto GetLookups();
}

/// <summary>Static lookups: enum options in declaration order with Hebrew labels, years ascending.</summary>
public sealed class LookupService : ILookupService
{
    private static readonly LookupsDto Lookups = new(
        Enum.GetValues<ApplicantType>().Select(v => new LookupOption(v.ToString(), v.Label())).ToList(),
        Enum.GetValues<SupportField>().Select(v => new LookupOption(v.ToString(), v.Label())).ToList(),
        Enum.GetValues<RequestStatus>().Select(v => new LookupOption(v.ToString(), v.Label())).ToList(),
        SupportedYears.All);

    public LookupsDto GetLookups() => Lookups;
}
