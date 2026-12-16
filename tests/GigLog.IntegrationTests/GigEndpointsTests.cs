using System.Net;
using System.Net.Http.Json;
using System.Text;

using GigLog.Application.Common;
using GigLog.Application.Gigs;

namespace GigLog.IntegrationTests;

public class GigEndpointsTests(GigLogApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task CreateReturnsTheGigWithItsVenueAndArtists()
    {
        var venue = await CreateVenueAsync("Hall");
        var headliner = await CreateArtistAsync("Headliner");
        var support = await CreateArtistAsync("Support");

        var response = await Client.PostAsJsonAsync(
            "/api/gigs",
            new GigRequest(venue.Id, [support.Id, headliner.Id], new DateOnly(2024, 3, 9), 5, "  Brilliant  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var gig = await Client.GetFromJsonAsync<GigResponse>(response.Headers.Location);
        Assert.Equal("Hall", gig!.Venue.Name);
        Assert.Equal(["Headliner", "Support"], gig.Artists.Select(a => a.Name));
        Assert.Equal(new DateOnly(2024, 3, 9), gig.Date);
        Assert.Equal(5, gig.Rating);
        Assert.Equal("Brilliant", gig.Notes);
    }

    [Fact]
    public async Task UnknownVenueAndArtistsAreValidationErrors()
    {
        var artist = await CreateArtistAsync("Real");

        var response = await Client.PostAsJsonAsync(
            "/api/gigs",
            new GigRequest(77, [artist.Id, 88], new DateOnly(2024, 3, 9), 3, null));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Equal(["Venue 77 does not exist."], problem.Errors["venueId"]);
        Assert.Equal(["These artists do not exist: 88."], problem.Errors["artistIds"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task ARatingOutsideOneToFiveIsRejected(int rating)
    {
        var venue = await CreateVenueAsync("Hall");
        var artist = await CreateArtistAsync("Band");

        var response = await Client.PostAsJsonAsync("/api/gigs", new GigRequest(venue.Id, [artist.Id], new DateOnly(2024, 1, 1), rating, null));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("rating", problem.Errors.Keys);
    }

    [Fact]
    public async Task AFutureDateIsRejected()
    {
        var venue = await CreateVenueAsync("Hall");
        var artist = await CreateArtistAsync("Band");
        var nextYear = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1);

        var response = await Client.PostAsJsonAsync("/api/gigs", new GigRequest(venue.Id, [artist.Id], nextYear, 3, null));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("date", problem.Errors.Keys);
    }

    [Fact]
    public async Task ADateLeftOutOfTheJsonIsAValidationProblem()
    {
        var venue = await CreateVenueAsync("Hall");
        var artist = await CreateArtistAsync("Band");

        var response = await Client.PostAsJsonAsync("/api/gigs", new { venueId = venue.Id, artistIds = new[] { artist.Id }, rating = 4 });

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("date", problem.Errors.Keys);
    }

    [Fact]
    public async Task MalformedJsonIsABadRequestProblem()
    {
        using var content = new StringContent("{\"venueId\": ", Encoding.UTF8, "application/json");

        var response = await Client.PostAsync(new Uri("/api/gigs", UriKind.Relative), content);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GigsCanBeFilteredByArtistVenueAndYear()
    {
        var leeds = await CreateVenueAsync("Leeds Hall");
        var york = await CreateVenueAsync("York Hall", "York");
        var alpha = await CreateArtistAsync("Alpha");
        var beta = await CreateArtistAsync("Beta");
        await CreateGigAsync(leeds, [alpha], new DateOnly(2023, 12, 31));
        await CreateGigAsync(leeds, [alpha, beta], new DateOnly(2024, 1, 1));
        await CreateGigAsync(york, [beta], new DateOnly(2024, 6, 1));
        await CreateGigAsync(york, [alpha], new DateOnly(2025, 2, 2));

        Assert.Equal(3, (await ListAsync($"artistId={alpha.Id}")).TotalCount);
        Assert.Equal(2, (await ListAsync($"venueId={york.Id}")).TotalCount);
        Assert.Equal(2, (await ListAsync("year=2024")).TotalCount);

        var combined = await ListAsync($"artistId={beta.Id}&venueId={leeds.Id}&year=2024");
        var only = Assert.Single(combined.Items);
        Assert.Equal(new DateOnly(2024, 1, 1), only.Date);
    }

    [Fact]
    public async Task ListIsPagedAndNewestFirst()
    {
        var venue = await CreateVenueAsync("Hall");
        var artist = await CreateArtistAsync("Band");
        var first = new DateOnly(2024, 1, 1);
        for (var day = 0; day < 25; day++)
        {
            await CreateGigAsync(venue, [artist], first.AddDays(day));
        }

        var page = await ListAsync("page=2&pageSize=10");

        Assert.Equal(25, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
        Assert.Equal(10, page.Items.Count);
        Assert.Equal(first.AddDays(14), page.Items[0].Date);
        Assert.Equal(first.AddDays(5), page.Items[^1].Date);
    }

    [Fact]
    public async Task APageTooLargeToReachIsAValidationProblem()
    {
        var response = await Client.GetAsync(new Uri($"/api/gigs?page={int.MaxValue}&pageSize=100", UriKind.Relative));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("page", problem.Errors.Keys);
    }

    [Fact]
    public async Task AnOutOfRangePageSizeIsAValidationProblem()
    {
        var response = await Client.GetAsync(new Uri("/api/gigs?pageSize=101", UriKind.Relative));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("pageSize", problem.Errors.Keys);
    }

    [Fact]
    public async Task UpdateReplacesTheLineUp()
    {
        var venue = await CreateVenueAsync("Hall");
        var alpha = await CreateArtistAsync("Alpha");
        var beta = await CreateArtistAsync("Beta");
        var gamma = await CreateArtistAsync("Gamma");
        var gig = await CreateGigAsync(venue, [alpha, beta], new DateOnly(2024, 1, 1));

        var response = await Client.PutAsJsonAsync(
            $"/api/gigs/{gig.Id}",
            new GigRequest(venue.Id, [beta.Id, gamma.Id], new DateOnly(2024, 1, 2), 2, "Changed"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await Client.GetFromJsonAsync<GigResponse>($"/api/gigs/{gig.Id}");
        Assert.Equal(["Beta", "Gamma"], fetched!.Artists.Select(a => a.Name));
        Assert.Equal(2, fetched.Rating);
        Assert.Equal("Changed", fetched.Notes);
    }

    [Fact]
    public async Task DeleteRemovesTheGig()
    {
        var gig = await CreateGigAsync(await CreateVenueAsync("Hall"), [await CreateArtistAsync("Band")], new DateOnly(2024, 1, 1));

        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync(new Uri($"/api/gigs/{gig.Id}", UriKind.Relative))).StatusCode);
        await AssertProblemAsync(await Client.GetAsync(new Uri($"/api/gigs/{gig.Id}", UriKind.Relative)), HttpStatusCode.NotFound);
    }

    private async Task<PagedResult<GigResponse>> ListAsync(string query) =>
        (await Client.GetFromJsonAsync<PagedResult<GigResponse>>($"/api/gigs?{query}"))!;
}
