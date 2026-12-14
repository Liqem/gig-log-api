using FluentValidation;

using GigLog.Application.Stats;
using GigLog.UnitTests.Fakes;

namespace GigLog.UnitTests.Application;

public class StatsServiceTests
{
    private readonly FakeStatsRepository _repository = new();
    private readonly StatsService _service;

    public StatsServiceTests()
    {
        _service = new StatsService(_repository);
    }

    [Fact]
    public async Task GigsPerYearAreInYearOrderAndAddUpToTheTotal()
    {
        _repository.Years.AddRange([new(2024, 3), new(2019, 1), new(2022, 2)]);

        var stats = await _service.GetAsync(5, CancellationToken.None);

        Assert.Equal([2019, 2022, 2024], stats.GigsPerYear.Select(y => y.Year));
        Assert.Equal(6, stats.TotalGigs);
    }

    [Fact]
    public async Task PassesTopThroughToTheRepository()
    {
        await _service.GetAsync(3, CancellationToken.None);

        Assert.Equal(3, _repository.RequestedTop);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task RejectsTopOutsideTheAllowedRange(int top)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() => _service.GetAsync(top, CancellationToken.None));

        Assert.Equal("top", Assert.Single(error.Errors).PropertyName);
    }

    [Fact]
    public async Task AnEmptyLogGivesEmptyStats()
    {
        var stats = await _service.GetAsync(5, CancellationToken.None);

        Assert.Equal(0, stats.TotalGigs);
        Assert.Empty(stats.GigsPerYear);
        Assert.Empty(stats.MostSeenArtists);
        Assert.Empty(stats.AverageRatingPerVenue);
    }

    [Fact]
    public void AverageRatingsAreRoundedToTwoPlaces()
    {
        // 4 + 4 + 5 = 13 over 3 gigs = 4.333...
        var result = StatsService.AverageRatings([new VenueRatingTotals(1, "Hall", "Leeds", 3, 13)]);

        Assert.Equal(4.33m, Assert.Single(result).AverageRating);
    }

    [Fact]
    public void HalfwayAveragesRoundAwayFromZero()
    {
        // 9 over 8 gigs = 1.125
        var result = StatsService.AverageRatings([new VenueRatingTotals(1, "Hall", "Leeds", 8, 9)]);

        Assert.Equal(1.13m, Assert.Single(result).AverageRating);
    }

    [Fact]
    public void VenuesAreOrderedByAverageThenGigCountThenName()
    {
        var result = StatsService.AverageRatings(
        [
            new VenueRatingTotals(1, "Bravo", "York", 2, 8), // 4.00 from 2 gigs
            new VenueRatingTotals(2, "Alpha", "York", 2, 8), // 4.00 from 2 gigs
            new VenueRatingTotals(3, "Charlie", "York", 4, 16), // 4.00 from 4 gigs
            new VenueRatingTotals(4, "Delta", "York", 1, 5), // 5.00
        ]);

        Assert.Equal(["Delta", "Charlie", "Alpha", "Bravo"], result.Select(v => v.Name));
    }

    [Fact]
    public void VenuesWithoutGigsAreLeftOut()
    {
        var result = StatsService.AverageRatings([new VenueRatingTotals(1, "Empty", "York", 0, 0)]);

        Assert.Empty(result);
    }
}
