using GigLog.Application.Stats;

namespace GigLog.UnitTests.Fakes;

internal sealed class FakeStatsRepository : IStatsRepository
{
    public List<YearCount> Years { get; } = [];

    public List<ArtistCount> Artists { get; } = [];

    public List<VenueRatingTotals> Venues { get; } = [];

    public int? RequestedTop { get; private set; }

    public Task<IReadOnlyList<YearCount>> GigsPerYearAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<YearCount>>(Years);

    public Task<IReadOnlyList<ArtistCount>> MostSeenArtistsAsync(int top, CancellationToken cancellationToken)
    {
        RequestedTop = top;
        return Task.FromResult<IReadOnlyList<ArtistCount>>(Artists.Take(top).ToList());
    }

    public Task<IReadOnlyList<VenueRatingTotals>> VenueRatingTotalsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VenueRatingTotals>>(Venues);
}
