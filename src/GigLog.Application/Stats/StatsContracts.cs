namespace GigLog.Application.Stats;

public sealed record YearCount(int Year, int GigCount);

public sealed record ArtistCount(int ArtistId, string Name, int GigCount);

/// <summary>Raw totals for one venue, as read from the database.</summary>
public sealed record VenueRatingTotals(int VenueId, string Name, string City, int GigCount, int RatingSum);

public sealed record VenueAverageRating(int VenueId, string Name, string City, int GigCount, decimal AverageRating);

public sealed record StatsResponse(
    int TotalGigs,
    IReadOnlyList<YearCount> GigsPerYear,
    IReadOnlyList<ArtistCount> MostSeenArtists,
    IReadOnlyList<VenueAverageRating> AverageRatingPerVenue);
