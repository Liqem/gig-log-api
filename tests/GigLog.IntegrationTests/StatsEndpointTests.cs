using System.Net.Http.Json;

using GigLog.Application.Stats;

namespace GigLog.IntegrationTests;

public class StatsEndpointTests(GigLogApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task StatsAreCalculatedByTheDatabase()
    {
        var leeds = await CreateVenueAsync("Leeds Hall");
        var york = await CreateVenueAsync("York Hall", "York");
        var alpha = await CreateArtistAsync("Alpha");
        var beta = await CreateArtistAsync("Beta");
        var gamma = await CreateArtistAsync("Gamma");
        await CreateArtistAsync("Never Seen");
        await CreateGigAsync(leeds, [alpha, beta], new DateOnly(2023, 5, 1), rating: 5);
        await CreateGigAsync(leeds, [alpha], new DateOnly(2024, 5, 1), rating: 4);
        await CreateGigAsync(leeds, [beta], new DateOnly(2024, 8, 1), rating: 4);
        await CreateGigAsync(york, [alpha, gamma], new DateOnly(2024, 9, 1), rating: 2);

        var stats = await Client.GetFromJsonAsync<StatsResponse>("/api/stats?top=2");

        Assert.Equal(4, stats!.TotalGigs);
        Assert.Equal([new YearCount(2023, 1), new YearCount(2024, 3)], stats.GigsPerYear);
        Assert.Equal([new ArtistCount(alpha.Id, "Alpha", 3), new ArtistCount(beta.Id, "Beta", 2)], stats.MostSeenArtists);
        Assert.Equal(
            [new VenueAverageRating(leeds.Id, "Leeds Hall", "Leeds", 3, 4.33m), new VenueAverageRating(york.Id, "York Hall", "York", 1, 2m)],
            stats.AverageRatingPerVenue);
    }

    [Fact]
    public async Task AnEmptyLogHasEmptyStats()
    {
        var stats = await Client.GetFromJsonAsync<StatsResponse>("/api/stats");

        Assert.Equal(0, stats!.TotalGigs);
        Assert.Empty(stats.GigsPerYear);
        Assert.Empty(stats.MostSeenArtists);
        Assert.Empty(stats.AverageRatingPerVenue);
    }

    [Fact]
    public async Task TopIsValidated()
    {
        var response = await Client.GetAsync(new Uri("/api/stats?top=0", UriKind.Relative));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("top", problem.Errors.Keys);
    }
}
