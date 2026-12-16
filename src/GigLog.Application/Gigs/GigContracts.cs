using GigLog.Application.Artists;
using GigLog.Application.Venues;
using GigLog.Domain;

namespace GigLog.Application.Gigs;

public sealed record GigRequest(int VenueId, IReadOnlyList<int> ArtistIds, DateOnly Date, int Rating, string? Notes)
{
    public const int MaxArtists = 100;
}

/// <summary>Filters and paging for listing gigs. Every filter is optional.</summary>
public sealed record GigQuery(int? ArtistId = null, int? VenueId = null, int? Year = null, int Page = 1, int PageSize = 20)
{
    public const int MaxPageSize = 100;
}

public sealed record GigResponse(
    int Id,
    DateOnly Date,
    int Rating,
    string? Notes,
    VenueResponse Venue,
    IReadOnlyList<ArtistResponse> Artists)
{
    public static GigResponse From(Gig gig) => new(
        gig.Id,
        gig.Date,
        gig.Rating,
        gig.Notes,
        VenueResponse.From(gig.Venue),
        gig.Artists.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).Select(ArtistResponse.From).ToList());
}
