namespace GigLog.Application.Stats;

public interface IStatsRepository
{
    Task<IReadOnlyList<YearCount>> GigsPerYearAsync(CancellationToken cancellationToken);

    /// <summary>The artists seen most often, most first, ties broken by name.</summary>
    Task<IReadOnlyList<ArtistCount>> MostSeenArtistsAsync(int top, CancellationToken cancellationToken);

    Task<IReadOnlyList<VenueRatingTotals>> VenueRatingTotalsAsync(CancellationToken cancellationToken);
}
